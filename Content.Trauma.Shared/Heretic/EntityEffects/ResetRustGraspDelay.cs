// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Timing.Components;
using Content.Trauma.Shared.Heretic.Components.PathSpecific.Rust;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.EntityEffects;

/// <summary>
/// Resets rust path's mansus grasp rusting delay, applied on grasp, user must be heretic
/// </summary>
public sealed partial class ResetRustGraspDelay : EntityEffectBase<ResetRustGraspDelay>
{
    [DataField]
    public float Multiplier = 1f;
}

public sealed partial class ResetRustGraspDelayEffectSystem : EntityEffectSystem<RustGraspComponent, ResetRustGraspDelay>
{
    [Dependency] private SharedMansusGraspSystem _grasp = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;

    protected override void Effect(Entity<RustGraspComponent> ent, ref EntityEffectEvent<ResetRustGraspDelay> args)
    {
        if (args.User is not { } user || !_heretic.TryGetHereticComponent(user, out var heretic, out _))
            return;

        if (!TryComp(ent, out UseDelayComponent? delay))
            return;

        _grasp.ResetRustGraspDelay((ent, ent.Comp, delay), heretic.PathStage, args.Effect.Multiplier);
    }
}
