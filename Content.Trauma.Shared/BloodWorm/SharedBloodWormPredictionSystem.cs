// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Body.Components;
using Content.Shared.DoAfter;
using Content.Shared.Humanoid;
using Content.Shared.Mobs.Systems;
using Content.Shared.Mobs;
using Content.Shared.Popups;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Traits.Assorted;
using Content.Medical.Common.Targeting;
using Content.Medical.Common.Damage;
using Content.Trauma.Shared.BloodWorm.Components;
using Content.Trauma.Shared.Silicon.Components;
using Robust.Shared.Audio.Systems;
using System.Numerics;

namespace Content.Trauma.Shared.BloodWorm;

public abstract partial class SharedBloodWormPredictionSystem : EntitySystem
{
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private MobStateSystem _mobs = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private MobThresholdSystem _thresholds = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormLeechActionEvent>(OnLeech);
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormInvadeActionEvent>(OnInvade);
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormLeaveHostActionEvent>(OnLeaveHost);
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormSpitActionEvent>(OnSpit);
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormInjectActionEvent>(OnInject);
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormReviveHostActionEvent>(OnRevive);
        SubscribeLocalEvent<BloodWormResourceComponent, BloodWormMatureActionEvent>(OnMature);
    }

    private void OnLeech(Entity<BloodWormResourceComponent> ent, ref BloodWormLeechActionEvent args)
    {
        if (args.Handled)
            return;

        if (TryCancelLeech(ent))
            return;

        if (!HasComp<BloodstreamComponent>(args.Target))
        {
            _popup.PopupClient(Loc.GetString("blood-worm-target-no-blood"), ent, ent);
            return;
        }

        if (!PrepareLeech(ent, args.Target))
            return;

        var doAfter = new DoAfterArgs(EntityManager, ent, args.StartupDelay,
            new BloodWormLeechDoAfterEvent { DrainAmount = args.DrainAmount, TickDelay = args.TickDelay }, ent, target: args.Target)
        {
            BreakOnMove = false,
            BreakOnDamage = true,
            DistanceThreshold = 1.5f,
            RequireCanInteract = true,
            CancelDuplicate = false
        };

        if (!_doAfter.TryStartDoAfter(doAfter, out var id))
            return;

        LeechStarted(ent, id);
        args.Handled = true;
    }

    private void OnInvade(Entity<BloodWormResourceComponent> ent, ref BloodWormInvadeActionEvent args)
    {
        if (args.Handled)
            return;

        TryCancelLeech(ent);
        if (!PrepareInvade(ent, args.Target))
            return;

        var target = args.Target;
        LocId? failure = null;
        if (HasComp<SiliconComponent>(target))
            failure = "blood-worm-invade-no-silicon";
        else if (!HasComp<HumanoidProfileComponent>(target) || !HasComp<BloodstreamComponent>(target))
            failure = "blood-worm-invade-invalid";
        else if (!_mobs.IsDead(target))
            failure = "blood-worm-invade-only-dead";

        if (failure != null)
        {
            _popup.PopupClient(Loc.GetString(failure.Value), ent, ent);
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, ent, args.Delay, new BloodWormInvadeDoAfterEvent(), ent, target: target)
        {
            BreakOnMove = true,
            BreakOnWeightlessMove = true,
            BreakOnDamage = true,
            AttemptFrequency = AttemptFrequency.StartAndEnd
        };

        args.Handled = _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnLeaveHost(Entity<BloodWormResourceComponent> ent, ref BloodWormLeaveHostActionEvent args)
    {
        if (args.Handled || !CanLeaveHost(ent))
            return;

        if (_mobs.IsDead(ent))
        {
            LeaveDeadHost(ent);
            args.Handled = true;
            return;
        }

        var doAfter = new DoAfterArgs(EntityManager, ent, args.Delay, new BloodWormLeaveHostDoAfterEvent(), ent, target: ent)
        {
            BreakOnDamage = false,
            BreakOnMove = false,
            BreakOnWeightlessMove = false,
            RequireCanInteract = false,
            AttemptFrequency = AttemptFrequency.StartAndEnd
        };

        args.Handled = _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnSpit(Entity<BloodWormResourceComponent> ent, ref BloodWormSpitActionEvent args)
    {
        if (args.Handled)
            return;

        TryCancelLeech(ent);
        if (!TrySpendSpit(ent, args.BloodCost))
            return;

        var position = Transform(ent).Coordinates;
        var target = args.Target.ToMap(EntityManager, _transform).Position;
        var origin = position.ToMap(EntityManager, _transform).Position;
        var delta = target - origin;
        var direction = delta.LengthSquared() > 0.0001f
            ? Vector2.Normalize(delta)
            : Transform(ent).LocalRotation.ToWorldVec();
        if (direction.LengthSquared() <= 0.0001f)
            direction = Vector2.UnitX;

        var projectile = PredictedSpawnAtPosition(ent.Comp.SpitProjectile, position);
        _gun.ShootProjectile(projectile, direction, Vector2.Zero, ent, ent, ent.Comp.SpitProjectileSpeed);
        _audio.PlayPredicted(ent.Comp.SpitSound, ent, ent);
        args.Handled = true;
    }

    private void OnInject(Entity<BloodWormResourceComponent> ent, ref BloodWormInjectActionEvent args)
    {
        if (args.Handled || !CanLeaveHost(ent) || !TrySpendHealing(ent, args.BloodCost))
            return;

        Heal(ent, args.HealAmount);
        if (args.BloodHealAmount > 0f)
            _bloodstream.TryModifyBloodLevel((ent.Owner, CompOrNull<BloodstreamComponent>(ent)), FixedPoint2.New(args.BloodHealAmount));
        _popup.PopupPredicted(Loc.GetString("blood-worm-inject-success"), ent, ent);
        args.Handled = true;
    }

    private void OnRevive(Entity<BloodWormResourceComponent> ent, ref BloodWormReviveHostActionEvent args)
    {
        if (args.Handled || !CanLeaveHost(ent))
            return;

        Heal(ent, 150f);
        if (_mobs.IsDead(ent) && !HasComp<UnrevivableComponent>(ent) &&
            _thresholds.TryGetThresholdForState(ent, MobState.Dead, out var threshold) &&
            _thresholds.CheckVitalDamage((ent.Owner, CompOrNull<DamageableComponent>(ent))) < threshold)
            _mobs.ChangeMobState(ent, MobState.Critical);
        _popup.PopupPredicted(Loc.GetString("blood-worm-revive-success"), ent, ent);
        args.Handled = true;
    }

    private void OnMature(Entity<BloodWormResourceComponent> ent, ref BloodWormMatureActionEvent args)
    {
        if (args.Handled)
            return;

        TryCancelLeech(ent);
        if (!TryPrepareMature(ent))
            return;

        _audio.PlayPredicted(ent.Comp.MatureSound, ent, ent);
        FinishMature(ent);
        args.Handled = true;
    }

    private void Heal(EntityUid uid, float amount)
    {
        if (amount <= 0f || !TryComp<DamageableComponent>(uid, out var damageable))
            return;

        var damage = _damage.GetAllDamage((uid, damageable));
        var total = damage.GetTotal().Float();
        if (total <= 0f)
            return;

        var ratio = MathF.Min(total, amount) / total;
        var scaled = new DamageSpecifier();
        foreach (var (type, value) in damage.DamageDict)
        {
            if (value > 0)
                scaled.DamageDict[type] = -value * ratio;
        }

        _damage.TryChangeDamage((uid, damageable), scaled, ignoreResistances: true, interruptsDoAfters: false,
            targetPart: TargetBodyPart.All, splitDamage: SplitDamageBehavior.SplitEnsureAll);
    }

    private bool TryCancelLeech(EntityUid uid)
    {
        if (!TryComp<DoAfterComponent>(uid, out var active))
            return false;

        foreach (var (index, after) in active.DoAfters)
        {
            if (after.Cancelled || after.Completed || after.Args.Event is not BloodWormLeechDoAfterEvent)
                continue;

            _doAfter.Cancel(new DoAfterId(uid, index));
            LeechStarted(uid, null);
            return true;
        }

        return false;
    }

    protected virtual bool PrepareInvade(EntityUid worm, EntityUid target) => true;
    protected virtual bool PrepareLeech(EntityUid worm, EntityUid target) => true;
    protected virtual void LeechStarted(EntityUid worm, DoAfterId? id) { }
    protected virtual bool CanLeaveHost(EntityUid host) => true;
    protected virtual void LeaveDeadHost(EntityUid host) { }
    protected virtual void FinishMature(EntityUid worm) { }
    protected virtual bool TryPrepareMature(Entity<BloodWormResourceComponent> ent)
    {
        if (!ent.Comp.CanMature || ent.Comp.ConsumedBlood < ent.Comp.MatureCost)
            return false;

        ent.Comp.ConsumedBlood -= ent.Comp.MatureCost;
        ent.Comp.BloodAmount = (int) MathF.Round(MathF.Max(ent.Comp.ConsumedBlood, 0f));
        Dirty(ent);
        return true;
    }

    protected virtual bool TrySpendHealing(Entity<BloodWormResourceComponent> ent, float amount)
    {
        if (ent.Comp.ConsumedBlood < amount)
            return false;

        ent.Comp.ConsumedBlood -= MathF.Max(0f, amount);
        ent.Comp.BloodAmount = (int) MathF.Round(MathF.Max(ent.Comp.ConsumedBlood, 0f));
        Dirty(ent);
        return true;
    }
    protected virtual bool TrySpendSpit(Entity<BloodWormResourceComponent> ent, float amount)
    {
        if (ent.Comp.SpitBlood < amount)
            return false;

        ent.Comp.SpitBlood -= MathF.Max(0f, amount);
        Dirty(ent);
        return true;
    }
}
