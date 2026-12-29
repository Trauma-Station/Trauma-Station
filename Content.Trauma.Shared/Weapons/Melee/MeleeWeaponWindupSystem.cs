// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Hands;
using Content.Shared.Inventory.Events;
using Content.Shared.Mobs;
using Content.Shared.Weapons.Melee;
using Content.Trauma.Common.Weapons;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared.Weapons.Melee;

public abstract partial class MeleeWeaponWindupSystem : EntitySystem
{
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    [Dependency] private EntityQuery<ActiveMeleeWeaponWindupComponent> _activeQuery = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var query = EntityQueryEnumerator<ActiveMeleeWeaponWindupComponent, MeleeWeaponComponent>();
        while (query.MoveNext(out var uid, out var windup, out var melee))
        {
            if (_timing.CurTime < windup.WindupTimer)
                continue;

            var userXform = Transform(windup.UserUid);

            var targets = _melee.ArcRayCast(
                _transform.GetWorldPosition(userXform),
                windup.WindupDirection.ToWorldAngle(),
                windup.WindupIsHeavy ? melee.HeavyAngle ?? melee.Angle : melee.Angle,
                windup.WindupIsHeavy ? melee.HeavyRange ?? melee.Range : melee.Range,
                userXform.MapID,
                windup.UserUid);

            _melee.AttemptHeavyAttack(windup.UserUid, uid, melee, targets, userXform.Coordinates.Offset(windup.WindupDirection));
            RemCompDeferred<ActiveMeleeWeaponWindupComponent>(uid);
        }
    }

    /// <summary>
    /// Checks if an attack should be canceled according to windup behaviour, and starts a windup if required
    /// </summary>
    [SubscribeLocalEvent]
    public void TryApplyWindup(Entity<MeleeWeaponWindupComponent> ent, ref BeforeMeleeWindupEvent args)
    {
        if (_activeQuery.TryComp(ent, out var activeComp))
        {
            // If a windup is active and not yet finished, cancel the attack.
            args.Cancel = _timing.CurTime < activeComp.WindupTimer;
            return;
        }

        if ((args.IsLeftClick ? ent.Comp.LightWindup : ent.Comp.HeavyWindup) <= TimeSpan.Zero)
            return; // Windup for this attack type is 0

        args.Cancel = true;

        EnsureComp<ActiveMeleeWeaponWindupComponent>(ent, out activeComp);
        activeComp.WindupTimer = _timing.CurTime + (args.IsLeftClick ? ent.Comp.LightWindup : ent.Comp.HeavyWindup);
        activeComp.WindupIsHeavy = !args.IsLeftClick;
        activeComp.UserUid = args.User;
        var userPos = _transform.GetWorldPosition(Transform(args.User));
        var targetPos = _transform.ToMapCoordinates(GetCoordinates(args.Coordinates)).Position;
        activeComp.WindupDirection = targetPos - userPos;
        Dirty(ent.Owner, activeComp);
        _audio.PlayPredicted(
            activeComp.WindupIsHeavy ? ent.Comp.HeavyWindupSound : ent.Comp.LightWindupSound,
            ent.Owner,
            args.User);
        PredictedSpawnAtPosition(ent.Comp.WindupVfx, Transform(args.User).Coordinates);
    }


    [SubscribeLocalEvent]
    private void CancelWindupOnHandDeselect(Entity<ActiveMeleeWeaponWindupComponent> ent, ref HandDeselectedEvent args)
    {
        // Not using RemCompDeferred here to avoid potential shenanigans with dropping the weapon on the same tick when the windup happens
        RemComp<ActiveMeleeWeaponWindupComponent>(ent);
    }

    [SubscribeLocalEvent]
    private void CancelWindupOnHandUnqeuip(Entity<ActiveMeleeWeaponWindupComponent> ent, ref GotUnequippedHandEvent args)
    {
        RemComp<ActiveMeleeWeaponWindupComponent>(ent);
    }

    // Most glove type weapons won't have windups but I'll still do it for futureproofin
    [SubscribeLocalEvent]
    private void CancelWindupOnUnqeuip(Entity<ActiveMeleeWeaponWindupComponent> ent, ref GotUnequippedEvent args)
    {
        RemComp<ActiveMeleeWeaponWindupComponent>(ent);
    }

    [SubscribeLocalEvent]
    private void CancelWindupOnMobStateChange(Entity<ActiveMeleeWeaponWindupComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Alive)
            return;

        // Can't attack when not alive
        RemComp<ActiveMeleeWeaponWindupComponent>(ent);
    }
}
