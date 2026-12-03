// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.Clothing;
using Content.Shared.Damage.Events;
using Content.Shared.StatusEffect;
using Content.Shared.StatusEffectNew;
using Content.Trauma.Shared.Heretic.Components.Side;

namespace Content.Trauma.Shared.Heretic.Systems.Side;

public sealed partial class RealignmentSystem : EntitySystem
{
    [Dependency] private Content.Shared.StatusEffectNew.StatusEffectsSystem _status = default!;

    private static readonly ProtoId<StatusEffectPrototype> Pacified = "Pacified";

    [SubscribeLocalEvent]
    private void OnStatusEnded(Entity<RealignmentComponent> ent, ref StatusEffectEndedEvent args)
    {
        if (args.Key != Pacified)
            return;

        if (!_status.TryRemoveStatusEffect(ent, ent.Comp.RealignmentStatus))
            RemCompDeferred(ent.Owner, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnBeforeStatusEffect(Entity<RealignmentComponent> ent, ref BeforeStatusEffectAddedEvent args)
    {
        if (ent.Comp.RemovedEffects.Contains(args.Effect))
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnInit(Entity<RealignmentComponent> ent, ref MapInitEvent args)
    {
        foreach (var effect in ent.Comp.RemovedEffects)
        {
            _status.TryRemoveStatusEffect(ent, effect);
        }
    }

    [SubscribeLocalEvent]
    private void OnBeforeStamina(Entity<RealignmentComponent> ent, ref BeforeStaminaDamageEvent args)
    {
        if (args.Value <= 0)
            return;

        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnDelayedKnockdownAttempt(Entity<RealignmentComponent> ent, ref DelayedKnockdownAttemptEvent args)
    {
        args.Cancelled = true;
    }
}
