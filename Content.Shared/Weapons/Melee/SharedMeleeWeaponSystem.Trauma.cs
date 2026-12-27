// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.CCVar;
using Content.Goobstation.Common.Weapons;
using Content.Shared.Coordinates;
using Content.Shared.Damage;
using Content.Shared.Hands;
using Content.Shared.Interaction.Components;
using Content.Shared.Inventory.Events;
using Content.Shared.Item;
using Content.Shared.Mobs;
using Content.Shared.Tag;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Whitelist;
using Content.Trauma.Common.Knowledge.Systems;
using Content.Trauma.Common.Weapons;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Weapons.Melee;

/// <summary>
/// Trauma - extra stuff for melee system
/// </summary>
public abstract partial class SharedMeleeWeaponSystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private CommonKnowledgeSystem _knowledge = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    private EntityQuery<InteractionRelayComponent> _relayQuery;

    public static readonly ProtoId<TagPrototype> WideSwingIgnore = "WideSwingIgnore"; // for mice
    public static readonly EntProtoId MeleeKnowledge = "MeleeKnowledge";

    private float _shoveRange;
    private float _shoveSpeed;

    private void InitializeTrauma()
    {
        _relayQuery = GetEntityQuery<InteractionRelayComponent>();

        Subs.CVar(_cfg, GoobCVars.ShoveRange, x => _shoveRange = x, true);
        Subs.CVar(_cfg, GoobCVars.ShoveSpeed, x => _shoveSpeed = x, true);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<MeleeWeaponComponent, MeleeWeaponWindupComponent>();
        while (query.MoveNext(out var uid, out var melee, out var windup))
        {
            if (windup.WindupTimer is not { } timer ||
                windup.UserUid is not { } user ||
                Timing.CurTime < timer)
                continue;

            if (windup.WindupDirection is not { } direction)
                continue;

            var userXform = Transform(user);

            var targets = ArcRayCast(
                TransformSystem.GetWorldPosition(userXform),
                direction.ToWorldAngle(),
                windup.WindupIsHeavy ? melee.HeavyAngle ?? melee.Angle : melee.Angle,
                windup.WindupIsHeavy ? melee.HeavyRange ?? melee.Range : melee.Range,
                userXform.MapID,
                user);

            AttemptHeavyAttack(user, uid, melee, targets, userXform.Coordinates.Offset(direction));
            windup.UserUid = null; // Tests fail without this
        }
    }

    /// <summary>
    /// Checks if an attack should be canceled according to windup behaviour, and starts a windup if required
    /// </summary>
    public bool TryApplyWindup(EntityUid weaponUid, HeavyAttackEvent ev, EntityUid user)
    {
        if (!TryComp<MeleeWeaponWindupComponent>(weaponUid, out var windupComp))
            return false;

        if (windupComp.WindupTimer is { } timer &&
            Timing.CurTime < timer)
            return true; // Already waiting for another windup, no attack

        if ((ev.IsLeftClick ? windupComp.LightWindup : windupComp.HeavyWindup) <= TimeSpan.Zero)
            return false; // Windup for this attack type is 0

        if (windupComp.WindupTimer == null)
        {
            windupComp.WindupTimer = Timing.CurTime + (ev.IsLeftClick ? windupComp.LightWindup : windupComp.HeavyWindup);
            windupComp.WindupIsHeavy = !ev.IsLeftClick;
            windupComp.UserUid = user;

            var userPos = TransformSystem.GetWorldPosition(Transform(user));
            var targetPos = TransformSystem.ToMapCoordinates(GetCoordinates(ev.Coordinates)).Position;
            windupComp.WindupDirection = targetPos - userPos;

            Dirty(weaponUid, windupComp);

            _audio.PlayPredicted(
                windupComp.WindupIsHeavy ? windupComp.HeavyWindupSound : windupComp.LightWindupSound,
                weaponUid,
                user);
            PredictedSpawnAtPosition(windupComp.WindupVfx, Transform(user).Coordinates);

            return true; // Do not do the attack yet
        }

        // Windup completed, do the attack and reset the timer
        windupComp.WindupTimer = null;
        Dirty(weaponUid, windupComp);
        return false;
    }

    [SubscribeLocalEvent]
    private void CancelWindupOnHandDeselect(Entity<MeleeWeaponWindupComponent> ent, ref HandDeselectedEvent args)
    {
        ent.Comp.WindupTimer = null;
    }

    [SubscribeLocalEvent]
    private void CancelWindupOnHandUnqeuip(Entity<MeleeWeaponWindupComponent> ent, ref GotUnequippedHandEvent args)
    {
        ent.Comp.WindupTimer = null;
    }

    // Most glove type weapons won't have windups but I'll still do it for futureproofin
    [SubscribeLocalEvent]
    private void CancelWindupOnUnqeuip(Entity<MeleeWeaponWindupComponent> ent, ref GotUnequippedEvent args)
    {
        ent.Comp.WindupTimer = null;
    }

    [SubscribeLocalEvent]
    private void CancelWindupOnMobStateChange(Entity<MeleeWeaponWindupComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == Mobs.MobState.Alive) // Thanks to legacy goidanaming, MobState is MobStateSystem
            return;

        // Can't attack when not alive
        ent.Comp.WindupTimer = null;
    }

    public bool AttemptHeavyAttack(EntityUid user, EntityUid weaponUid, MeleeWeaponComponent weapon, HashSet<EntityUid> targets, EntityCoordinates coordinates)
        => AttemptAttack(user,
            weaponUid,
            weapon,
            new HeavyAttackEvent(GetNetEntity(weaponUid), GetNetEntitySet(targets), GetNetCoordinates(coordinates)),
            null);

    private float CalculateShoveStaminaDamage(EntityUid disarmer, EntityUid disarmed)
        => TryComp<ShovingComponent>(disarmer, out var shoving) ? shoving.StaminaDamage : ShovingComponent.DefaultStaminaDamage;

    private void PhysicalShove(EntityUid user, EntityUid target)
    {
        var userPos = TransformSystem.ToMapCoordinates(user.ToCoordinates()).Position;
        var targetPos = TransformSystem.ToMapCoordinates(target.ToCoordinates()).Position;
        if (userPos == targetPos)
            return; // no NaN

        var pushVector = (targetPos - userPos).Normalized() * _shoveRange;

        var animated = HasComp<ItemComponent>(target);

        _throwing.TryThrow(target, pushVector, _shoveRange * _shoveSpeed, animated: animated);
    }

    private void AdjustStaminaDamage(EntityUid user, ref float staminaDamage)
    {
        // TODO: use event for this bruh
        if (_knowledge.GetKnowledge(user, MeleeKnowledge) is {} melee)
        {
            staminaDamage *= 1 - _knowledge.SharpCurve(melee);
        }
    }

    private void AddExtraDamageExamine(MeleeWeaponComponent component, DamageSpecifier damageSpec, FormattedMessage message)
    {
        var ap = component.ResistanceBypass ? 100 : (int) Math.Round(damageSpec.ArmorPenetration * 100);
        var clickMult = (int) Math.Round((component.ClickPartDamageMultiplier * component.ClickDamageModifier.Float() - 1f) * 100);
        var heavyMult = (int) Math.Round((component.HeavyPartDamageMultiplier - 1f) * 100);

        ModifyMessage(message, "armor-penetration", ap);
        ModifyMessage(message, "click-damage-modifier", clickMult);
        ModifyMessage(message, "heavy-damage-modifier", heavyMult);
    }

    private void ModifyMessage(FormattedMessage message, LocId loc, int value)
    {
        if (value == 0)
            return;
        var abs = Math.Abs(value);
        message.AddMarkupPermissive("\n" + Loc.GetString(loc, ("arg", value / abs), ("abs", abs)));
    }

    protected bool RaiseInRangeEvent(EntityUid ent,
        EntityUid target,
        float range,
        EntityCoordinates? targetCoordinates,
        Angle? targetAngle,
        out bool inRange,
        out EntityUid source)
    {
        var ev = new MeleeInRangeEvent(ent, target, range, targetCoordinates, targetAngle);
        RaiseLocalEvent(ent, ref ev);
        inRange = ev.InRange;
        source = ev.User;
        return ev.Handled;
    }

    public void ResetMeleeCooldown(Entity<MeleeWeaponComponent?> ent, EntityUid user)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var attackRate = GetAttackRate(ent, user, ent.Comp);
        if (attackRate.Equals(0f))
            return;

        var curTime = Timing.CurTime;
        var minimum = curTime + TimeSpan.FromSeconds(1 / attackRate);

        if (minimum < ent.Comp.NextAttack)
            return;

        ent.Comp.NextAttack = minimum;
        ResetUndamagedSwingsCount(ent!);
        DirtyField(ent, nameof(MeleeWeaponComponent.NextAttack));
    }
}
