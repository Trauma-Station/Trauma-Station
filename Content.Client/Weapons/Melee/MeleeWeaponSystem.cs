// <Trauma>
using Content.Goobstation.Common.Weapons;
using Content.Trauma.Common.Weapons;
// </Trauma>
using System.Linq;
using System.Numerics;
using Content.Client.Gameplay;
using Content.Shared.CCVar;
using Content.Shared.Effects;
using Content.Shared.IdentityManagement;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Components;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Components;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Client.State;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Client.Weapons.Melee;

public sealed partial class MeleeWeaponSystem : SharedMeleeWeaponSystem
{
    // <Trauma>
    [Dependency] private TransformSystem _transform = default!;
    // </Trauma>
    [Dependency] private IEyeManager _eyeManager = default!;
    [Dependency] private IInputManager _inputManager = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IStateManager _stateManager = default!;
    [Dependency] private AnimationPlayerSystem _animation = default!;
    [Dependency] private InputSystem _inputSystem = default!;
    [Dependency] private SharedColorFlashEffectSystem _color = default!;
    [Dependency] private MapSystem _map = default!;
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private IConfigurationManager _cfg = default!;

    private const string MeleeLungeKey = "melee-lunge";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<MeleeLungeEvent>(OnMeleeLunge);
        UpdatesOutsidePrediction = true;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        UpdateEffects();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!Timing.IsFirstTimePredicted)
            return;

        var entityNull = _player.LocalEntity;

        if (entityNull == null)
            return;

        var entity = entityNull.Value;

        if (!TryGetWeapon(entity, out var weaponUid, out var weapon))
            return;

        if (!CombatMode.IsInCombatMode(entity) || !Blocker.CanAttack(entity, weapon: (weaponUid, weapon)))
        {
            weapon.Attacking = false;
            return;
        }

        var useDown = _inputSystem.CmdStates.GetState(EngineKeyFunctions.Use);
        var altDown = _inputSystem.CmdStates.GetState(EngineKeyFunctions.UseSecondary);

        if (weapon.AutoAttack || useDown != BoundKeyState.Down && altDown != BoundKeyState.Down || _cfg.GetCVar(CCVars.ControlHoldToAttackMelee))
        {
            if (weapon.Attacking)
            {
                RaisePredictiveEvent(new StopAttackEvent(GetNetEntity(weaponUid)));
            }
        }

        if (weapon.Attacking || weapon.NextAttack > Timing.CurTime)
        {
            return;
        }

        // TODO using targeted actions while combat mode is enabled should NOT trigger attacks.

        var mousePos = _eyeManager.PixelToMap(_inputManager.MouseScreenPosition);

        if (mousePos.MapId == MapId.Nullspace)
        {
            return;
        }

        EntityCoordinates coordinates;

        if (Maps.TryFindGridAt(mousePos, out var gridUid, out _))
        {
            coordinates = TransformSystem.ToCoordinates(gridUid, mousePos);
        }
        else
        {
            coordinates = TransformSystem.ToCoordinates(_map.GetMap(mousePos.MapId), mousePos);
        }

        // If the gun has AltFireComponent, it can be used to attack.
        if (TryComp<GunComponent>(weaponUid, out var gun) && gun.UseKey)
        {
            if (!TryComp<AltFireMeleeComponent>(weaponUid, out var altFireComponent) || altDown != BoundKeyState.Down)
                return;

            switch(altFireComponent.AttackType)
            {
                case AltFireAttackType.Light:
                    ClientLightAttack(entity, mousePos, coordinates, weaponUid, weapon);
                    break;

                case AltFireAttackType.Heavy:
                    ClientHeavyAttack(entity, coordinates, weaponUid, weapon);
                    break;

                case AltFireAttackType.Disarm:
                    ClientDisarm(entity, mousePos, coordinates);
                    break;
            }

            return;
        }

        // Heavy attack.
        if (altDown == BoundKeyState.Down)
        {
            // <Trauma>
            if (!weapon.CanHeavyAttack)
            {
                return;
            }
            // </Trauma>

            // If it's an unarmed attack then do a disarm
            if (weapon.AltDisarm && weaponUid == entity)
            {
                ClientDisarm(entity, mousePos, coordinates);
                return;
            }

            // <Trauma>
            var ev = new PreHeavyAttackEvent(GetDirection());
            RaiseLocalEvent(weaponUid, ev);
            if (ev.Handled)
                return;

            // Helper func
            Vector2 GetDirection()
            {
                var userXform = Transform(entity);
                var targetMap = _transform.ToMapCoordinates(coordinates);

                if (targetMap.MapId != userXform.MapID)
                    return Vector2.Zero;

                var userPos = TransformSystem.GetWorldPosition(userXform);
                return targetMap.Position - userPos;
            }
            // </Trauma>

            ClientHeavyAttack(entity, coordinates, weaponUid, weapon);
            return;
        }

        // Light attack
        if (useDown == BoundKeyState.Down)
            ClientLightAttack(entity, mousePos, coordinates, weaponUid, weapon);
    }

    public override bool InRange(EntityUid user, EntityUid target, float range, ICommonSession? session, out EntityUid source) // Trauma - made public, added source
    {
        var xform = Transform(target);
        var targetCoordinates = xform.Coordinates;
        var targetLocalAngle = xform.LocalRotation;

        // <Trauma>
        if (RaiseInRangeEvent(user, target, range, targetCoordinates, targetLocalAngle, out var inRange, out source))
            return inRange;
        // </Trauma>

        return Interaction.InRangeUnobstructed(user, target, targetCoordinates, targetLocalAngle, range, overlapCheck: false);
    }

    protected override void DoDamageEffect(HashSet<EntityUid> targets, EntityUid? user, TransformComponent targetXform)
    {
        // Server never sends the event to us for predictiveeevent.
        _color.RaiseEffect(Color.Red, targets.ToList(), Filter.Local());
    }

    /// <summary>
    /// Raises a heavy attack event with the relevant attacked entities.
    /// This is to avoid lag effecting the client's perspective too much.
    /// </summary>
    private void ClientHeavyAttack(EntityUid user, EntityCoordinates coordinates, EntityUid meleeUid, MeleeWeaponComponent component)
    {
        // Only run on first prediction to avoid the potential raycast entities changing.
        if (!TryComp(user, out TransformComponent? userXform) ||
            !Timing.IsFirstTimePredicted)
        {
            return;
        }

        var targetMap = TransformSystem.ToMapCoordinates(coordinates);

        if (targetMap.MapId != userXform.MapID)
            return;

        var userPos = TransformSystem.GetWorldPosition(userXform);
        var direction = targetMap.Position - userPos;
        // <Trauma>
        var distance = MathF.Min(component.HeavyRange ?? component.Range, direction.Length()); // Check if HeavyRange is defined

        // This should really be improved. GetEntitiesInArc uses pos instead of bounding boxes.
        // Server will validate it with InRangeUnobstructed.
        var entities = GetNetEntitySet(ArcRayCast(userPos, direction.ToWorldAngle(), component.HeavyAngle ?? component.Angle, distance, userXform.MapID, user));
        // </Trauma>
        entities = entities.Take(Math.Min(MaxTargets, entities.Count)).ToHashSet();
        RaisePredictiveEvent(new HeavyAttackEvent(GetNetEntity(meleeUid), entities, GetNetCoordinates(coordinates)));
    }

    private void ClientDisarm(EntityUid attacker, MapCoordinates mousePos, EntityCoordinates coordinates)
    {
        EntityUid? target = null;

        if (_stateManager.CurrentState is GameplayStateBase screen)
            target = screen.GetDamageableClickedEntity(mousePos); // Goob edit

        RaisePredictiveEvent(new DisarmAttackEvent(GetNetEntity(target), GetNetCoordinates(coordinates)));
    }

    private void ClientLightAttack(EntityUid attacker, MapCoordinates mousePos, EntityCoordinates coordinates, EntityUid weaponUid, MeleeWeaponComponent meleeComponent, bool isLeftClick = true) // Trauma - added isLeftClick
    {
        var attackerPos = TransformSystem.GetMapCoordinates(attacker);

        // <Trauma>
        if (mousePos.MapId != attackerPos.MapId)
            return;

        EntityUid? target = null;

        if (_stateManager.CurrentState is GameplayStateBase screen)
            target = screen.GetDamageableClickedEntity(mousePos);

        var ev = new GetLightAttackRangeEvent(target, attacker, meleeComponent.Range);
        RaiseLocalEvent(weaponUid, ref ev);

        if (meleeComponent.LightAttackWideswing)
        {
            if ((attackerPos.Position - mousePos.Position).LengthSquared() > Math.Pow(ev.Range, 2) ||
                target == null ||
                !meleeComponent.CanPreciseAttack)
            {
                // Copypasted from heavy attack code so that I don't have to rewrite half of this file
                var targetMap = TransformSystem.ToMapCoordinates(coordinates);
                var userXform = Transform(attacker);
                var userPos = TransformSystem.GetWorldPosition(userXform);
                var direction = targetMap.Position - userPos;
                var distance = MathF.Min(meleeComponent.Range, direction.Length());

                var entities = GetNetEntitySet(ArcRayCast(userPos, direction.ToWorldAngle(), meleeComponent.Angle, distance, userXform.MapID, attacker));
                entities = entities.Take(Math.Min(MaxTargets, entities.Count)).ToHashSet();
                var heavyEv = new HeavyAttackEvent(GetNetEntity(weaponUid), entities, GetNetCoordinates(coordinates));
                heavyEv.IsLeftClick = true;
                RaisePredictiveEvent(heavyEv);

                return;
            }
        }
        else if ((attackerPos.Position - mousePos.Position).LengthSquared() > Math.Pow(ev.Range, 2) ||
            !meleeComponent.CanPreciseAttack)
        {
            return;
        }
        // </Trauma>

        // Don't light-attack if interaction will be handling this instead
        if (Interaction.CombatModeCanHandInteract(attacker, target))
            return;

        RaisePredictiveEvent(new LightAttackEvent(GetNetEntity(target), GetNetEntity(weaponUid), GetNetCoordinates(coordinates), isLeftClick)); // Trauma - isLeftClick
    }

    private void OnMeleeLunge(MeleeLungeEvent ev)
    {
        var ent = GetEntity(ev.Entity);
        var entWeapon = GetEntity(ev.Weapon);

        // Entity might not have been sent by PVS.
        if (Exists(ent) && Exists(entWeapon))
            DoLunge(ent, entWeapon, ev.Angle, ev.LocalPos, ev.Animation, ev.SpriteRotation, ev.FlipAnimation);
    }

    protected override void UndamagedAttack(Entity<MeleeWeaponComponent> ent, EntityUid target, EntityUid user)
    {
        if (ent.Comp.UndamagedAlertThreshold == 0)
            return;

        if (ent.Comp.LastUndamagedHitEntity != target)
        {
            ent.Comp.UndamagedSwings = 0;
            ent.Comp.LastUndamagedHitEntity = target;
        }

        ent.Comp.UndamagedSwings++;
        if (ent.Comp.UndamagedSwings >= ent.Comp.UndamagedAlertThreshold)
        {
            if (ent.Owner == user)
            {
                PopupSystem.PopupEntity(Loc.GetString("melee-self-weapon-dealt-no-damage", ("target", Identity.Entity(target, EntityManager, user))), target, user);
            }
            else
            {
                PopupSystem.PopupEntity(Loc.GetString("melee-weapon-dealt-no-damage", ("weapon", ent), ("target", Identity.Entity(target, EntityManager, user))), target, user);
            }

            ent.Comp.UndamagedSwings = 0;
        }
    }

    protected override void ResetUndamagedSwingsCount(Entity<MeleeWeaponComponent> ent)
    {
        ent.Comp.UndamagedSwings = 0;
    }
}
