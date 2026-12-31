// SPDX-License-Identifier: AGPL-3.0-or-later

// <Trauma>
using Content.Trauma.Common.Throwing;
// </Trauma>
using Content.Shared.Administration.Logs;
using Content.Shared.Camera;
using Content.Shared.Coordinates;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Database;
using Content.Shared.Effects;
using Content.Shared.Mobs.Components;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Trauma.Common.Armor;
using Robust.Shared.Network;
using Robust.Shared.Physics.Components;
using Robust.Shared.Player;

namespace Content.Shared.Damage.Systems;

/// <summary>
/// Trauma - shitcode moved out of server literally no reason for it to be there
/// </summary>
public abstract partial class SharedDamageOtherOnHitSystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private ISharedAdminLogManager _adminLogger = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private SharedColorFlashEffectSystem _color = default!;

    private List<EntityUid> _target = new(1);

    private EntityQuery<MobStateComponent> _mobQuery;

    private void InitializeTrauma()
    {
        _mobQuery = GetEntityQuery<MobStateComponent>();

        SubscribeLocalEvent<DamageOtherOnHitComponent, ThrowDoHitEvent>(OnDoHit);
    }

    private void OnDoHit(EntityUid uid, DamageOtherOnHitComponent component, ThrowDoHitEvent args)
    {
        if (TerminatingOrDeleted(args.Target))
            return;

        // <Trauma>
        if (args.Target == args.Component.Thrower)
            return;

        var damage = component.Damage * _damageable.UniversalThrownDamageModifier;

        var attemptEv = new BeforeDamageOtherOnHitEvent(args.Component.Thrower, args.Target, damage, new());
        RaiseLocalEvent(uid, ref attemptEv);
        if (attemptEv.Cancelled)
            return;

        var startedEv = new ThrownHitStartedEvent();
        RaiseLocalEvent(ref startedEv);
        var dmg = _damageable.ChangeDamage(args.Target, attemptEv.BaseDamage + attemptEv.BonusDamage, component.IgnoreResistances,
            origin: args.Component.Thrower, increaseOnly: component.IncreaseOnly);
        var finishedEv = new ThrownHitFinishedEvent(uid, args.Target, args.Component.Thrower, dmg);
        RaiseLocalEvent(ref finishedEv);

        // For stuff that cares about it being attacked.
        var attackedEvent = new AttackedEvent(args.Thrown, uid, args.Target.ToCoordinates());
        RaiseLocalEvent(args.Target, attackedEvent);
        // </Trauma>

        // Log damage only for mobs. Useful for when people throw spears at each other, but also avoids log-spam when explosions send glass shards flying.
        if (_mobQuery.HasComp(args.Target))
            _adminLogger.Add(LogType.ThrowHit, $"{ToPrettyString(args.Target):target} received {dmg.GetTotal():damage} damage from collision");

        if (!dmg.Empty && _net.IsClient) // prevent double flash
        {
            _target.Clear();
            _target.Add(args.Target);
            _color.RaiseEffect(Color.Red, _target, Filter.Pvs(args.Target, entityManager: EntityManager));
        }

        _gun.PlayImpactSound(args.Target, dmg, component.SoundHit, component.ForceSound); // Trauma - added SoundHit and ForceSound
        if (TryComp<PhysicsComponent>(uid, out var body) && body.LinearVelocity.LengthSquared() > 0f)
        {
            var direction = body.LinearVelocity.Normalized();
            _recoil.KickCamera(args.Target, direction);
        }
    }
}
