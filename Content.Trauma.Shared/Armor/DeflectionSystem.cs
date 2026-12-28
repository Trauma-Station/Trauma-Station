// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Blocking.Components;
using Content.Shared.Damage;
using Content.Shared.Projectiles;
using Content.Shared.Random.Helpers;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Trauma.Common.Armor;
using Content.Trauma.Common.Blocking;
using Content.Trauma.Common.Throwing;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared.Armor;

public sealed partial class DeflectionSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedProjectileSystem _projectile = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private ThrowingSystem _throwing = default!;
    [Dependency] private ThrownItemSystem _thrownItem = default!;

    [Dependency] private EntityQuery<BlockingComponent> _blockingQuery;
    [Dependency] private EntityQuery<PhysicsComponent> _physicsQuery;
    [Dependency] private EntityQuery<ThrownItemComponent> _thrownQuery;

    private readonly Dictionary<EntityUid, (EntityUid Target, Vector2 Direction, float Speed, float Kept)> _pending = new();

    /// <summary>
    /// The last armor or shield that took part in the current hit.
    /// </summary>
    private Entity<DeflectionComponent>? _candidate;
    private bool _inHit;
    private DamageSpecifier? _projectileDamage;
    private bool? _roll;
    private bool _shieldDeflected;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var (item, hit) in _pending)
        {
            if (TerminatingOrDeleted(item))
                continue;

            _projectile.EmbedDetach(item, null);
            if (TerminatingOrDeleted(item) || !_physicsQuery.TryComp(item, out var physics))
                continue;

            _physics.SetLinearVelocity(item, Vector2.Zero, body: physics);
            if (_thrownQuery.TryComp(item, out var thrown))
                _thrownItem.StopThrow(item, thrown);
            RemComp<DeflectedComponent>(item);

            if (hit.Direction == Vector2.Zero
                || !_throwing.TryThrow(item, hit.Direction, hit.Speed, user: hit.Target, pushbackRatio: 0f, recoil: false))
                continue;

            var deflected = EnsureComp<DeflectedComponent>(item);
            deflected.DamageKept = hit.Kept;
            Dirty(item, deflected);
        }

        _pending.Clear();
    }

    public void BeginHit(DamageSpecifier? projectileDamage = null)
    {
        _candidate = null;
        _roll = null;
        _shieldDeflected = false;
        _inHit = true;
        _projectileDamage = projectileDamage;
    }

    /// <summary>
    /// Rolls early, for armor that acts differently when it deflects.
    /// </summary>
    public bool RollDeflect(EntityUid armor)
    {
        if (!_inHit || _candidate is not { } deflector || deflector.Owner != armor)
            return false;

        if (_projectileDamage is { } damage
            && !deflector.Comp.Types.Any(type => damage.DamageDict.ContainsKey(type)))
            return false;

        _roll ??= Roll(deflector);
        return _roll.Value;
    }

    private bool Roll(Entity<DeflectionComponent> deflector)
    {
        var chance = deflector.Comp.Chance;
        if (_blockingQuery.TryComp(deflector, out var blocking) && !blocking.IsRaised)
            chance *= deflector.Comp.PassiveChanceModifier;

        var rand = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(deflector));
        return rand.Prob(chance);
    }

    [SubscribeLocalEvent]
    private void OnArmorModify(Entity<DeflectionComponent> ent, ref ArmorDurabilityModifyEvent args)
    {
        if (!_shieldDeflected)
            _candidate = ent;
    }

    [SubscribeLocalEvent]
    private void OnShieldModify(Entity<DeflectionComponent> ent, ref GetShieldModifierEvent args)
    {
        _candidate = ent;
        _roll = null; // The shield gets its own roll
    }

    [SubscribeLocalEvent]
    private void OnShieldDeflect(Entity<DeflectionComponent> ent, ref ShieldDeflectAttemptEvent args)
    {
        if (DamageSpecifier.ApplyModifierSet(args.Damage, args.Modifiers).GetTotal() > 0)
            return;

        _shieldDeflected = RollDeflect(ent);
        args.Deflected = _shieldDeflected;
    }


    /// <summary>
    /// Bounces a projectile off the target if the hit was fully resisted and the roll succeeds.
    /// </summary>
    public bool DeflectProjectile(Entity<ProjectileComponent, PhysicsComponent> ent, EntityUid target, DamageSpecifier? dealt)
    {
        var (uid, projectile, physics) = ent;
        _inHit = false;
        if (_candidate is not { } deflector
            || !deflector.Comp.Types.Any(type => projectile.Damage.DamageDict.ContainsKey(type))
            || !TryRedirect(uid, physics, target, dealt))
            return false;

        // The wearer counts as the shooter now, so the original shooter can be hit
        _projectile.SetShooter(uid, projectile, target);
        _gun.SetTarget(uid, null, out _);
        projectile.IgnoredEntities.Clear();
        projectile.IgnoredEntities.Add(target);
        projectile.Damage *= deflector.Comp.DamageKept;
        projectile.ProjectileSpent = false;
        Dirty(uid, projectile);
        return true;
    }

    [SubscribeLocalEvent]
    private void OnThrownHitStarted(ref ThrownHitStartedEvent args)
    {
        BeginHit();
    }

    [SubscribeLocalEvent]
    private void OnThrownHitFinished(ref ThrownHitFinishedEvent args)
    {
        _inHit = false;
        if (!_net.IsServer || _candidate is not { } deflector || args.Dealt.AnyPositive())
            return;

        _candidate = null;

        // Zero means it was blocked but just drops
        var direction = Vector2.Zero;
        if ((_roll ?? Roll(deflector)) && args.Thrower is { } thrower)
        {
            var incoming = _transform.GetMapCoordinates(args.Target).Position - _transform.GetMapCoordinates(thrower).Position;
            if (incoming.LengthSquared() < 0.01f)
                incoming = _transform.GetWorldRotation(thrower).ToWorldVec();

            var side = _timing.CurTick.Value % 2 == 0 ? 1 : -1;
            var turn = Angle.FromDegrees(side * deflector.Comp.AngleDegrees);
            direction = turn.RotateVec(Vector2.Normalize(incoming)) * deflector.Comp.ThrownDistance;
        }

        _pending[args.Item] = (args.Target, direction, deflector.Comp.ThrownSpeed, deflector.Comp.DamageKept);
    }

    private bool TryRedirect(EntityUid uid, PhysicsComponent physics, EntityUid target, DamageSpecifier? dealt)
    {
        if (_candidate is not { } deflector || dealt?.AnyPositive() == true)
            return false;

        _candidate = null;
        if (!(_roll ?? Roll(deflector)))
            return false;

        // Glance off whichever side was hit, so client and server agree
        var velocity = _physics.GetMapLinearVelocity(uid, component: physics);
        var offset = _transform.GetMapCoordinates(uid).Position - _transform.GetMapCoordinates(target).Position;
        var side = velocity.X * offset.Y - velocity.Y * offset.X >= 0f ? 1f : -1f;
        var turn = Angle.FromDegrees(side * deflector.Comp.AngleDegrees);

        _physics.SetLinearVelocity(uid, physics.LinearVelocity + turn.RotateVec(velocity) - velocity, body: physics);
        _transform.SetLocalRotation(uid, Transform(uid).LocalRotation + turn);
        return true;
    }

    [SubscribeLocalEvent]
    private void OnDeflectedDamage(Entity<DeflectedComponent> ent, ref BeforeDamageOtherOnHitEvent args)
    {
        args.BaseDamage *= ent.Comp.DamageKept;
    }

    [SubscribeLocalEvent]
    private void OnDeflectedStop(Entity<DeflectedComponent> ent, ref StopThrowEvent args)
    {
        RemCompDeferred<DeflectedComponent>(ent);
    }
}
