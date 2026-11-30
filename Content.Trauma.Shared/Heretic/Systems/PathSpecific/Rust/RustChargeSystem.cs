// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Medical.Common.Targeting;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Destructible;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Tag;
using Content.Shared.Throwing;
using Content.Trauma.Shared.Heretic.Components.PathSpecific.Rust;
using Content.Trauma.Shared.Heretic.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics.Events;

namespace Content.Trauma.Shared.Heretic.Systems.PathSpecific.Rust;

public sealed partial class SharedRustChargeSystem : EntitySystem
{
    [Dependency] private SharedDestructibleSystem _destructible = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private TagSystem _tag = default!;

    [Dependency] private EntityQuery<RustableSurfaceComponent> _rustableQuery = default!;
    [Dependency] private EntityQuery<MobStateComponent> _mobQuery = default!;

    [SubscribeLocalEvent]
    private void OnMagicAttempt(Entity<RustChargeComponent> ent, ref HereticMagicCastAttemptEvent args)
    {
        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnRustChargeShutdown(Entity<RustChargeComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent) || ent.Comp.HadAoeRust)
            return;

        RemCompDeferred<RustObjectsInRadiusComponent>(ent);
    }

    [SubscribeLocalEvent]
    private void OnKnockDownAttempt(Entity<RustChargeComponent> ent, ref KnockDownAttemptEvent args)
    {
        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnInteractAttempt(Entity<RustChargeComponent> ent, ref InteractionAttemptEvent args)
    {
        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnDownAttempt(Entity<RustChargeComponent> ent, ref DownAttemptEvent args)
    {
        args.Cancel();
    }

    [SubscribeLocalEvent]
    private void OnPreventCollide(Entity<RustChargeComponent> ent, ref PreventCollideEvent args)
    {
        if (!args.OtherFixture.Hard)
            return;

        var other = args.OtherEntity;

        if (!HasComp<DamageableComponent>(other) || _tag.HasTag(other, ent.Comp.IgnoreTag) ||
            ent.Comp.DamagedEntities.Contains(other))
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnStopThrow(Entity<RustChargeComponent> ent, ref StopThrowEvent args)
    {
        RemCompDeferred(ent.Owner, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnLand(Entity<RustChargeComponent> ent, ref LandEvent args)
    {
        RemCompDeferred(ent.Owner, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnCollide(Entity<RustChargeComponent> ent, ref StartCollideEvent args)
    {
        if (!args.OtherFixture.Hard)
            return;

        var other = args.OtherEntity;

        if (ent.Comp.DamagedEntities.Contains(other))
            return;

        _audio.PlayPredicted(ent.Comp.HitSound, ent, ent);

        ent.Comp.DamagedEntities.Add(other);

        if (!TryComp(other, out DamageableComponent? damageable) || _tag.HasTag(other, ent.Comp.IgnoreTag))
            return;

        // Damage mobs
        if (_mobQuery.HasComp(other))
        {
            _stun.KnockdownOrStun(other, ent.Comp.KnockdownTime);

            _damageable.TryChangeDamage((other, damageable),
                ent.Comp.Damage,
                targetPart: TargetBodyPart.Chest);

            return;
        }

        // Destroy structures
        if (_rustableQuery.TryComp(other, out var rustable) && rustable.MinPassiveLevel > 3)
            return;

        _destructible.DestroyEntity(other);
    }
}
