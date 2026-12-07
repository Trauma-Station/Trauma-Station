// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.PathSpecific.Rust;
using Content.Trauma.Shared.Heretic.Systems;
using Content.Trauma.Shared.Heretic.Systems.Abilities;

namespace Content.Trauma.Shared.Heretic.EntityConditions;

/// <summary>
/// Attempts to rust the wall assuming user is rust heretic
/// </summary>
public sealed partial class TryMakeRustWallCondition : EntityConditionBase<TryMakeRustWallCondition>
{
    [DataField]
    public bool BreakAlreadyRusted = true;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class TryMakeRustWallConditionSystem : EntityConditionSystem<RustableSurfaceComponent, TryMakeRustWallCondition>
{
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedHereticAbilitySystem _ability = default!;

    protected override void Condition(Entity<RustableSurfaceComponent> ent, ref EntityConditionEvent<TryMakeRustWallCondition> args)
    {
        if (args.SourceEnt is not { } user || !_heretic.TryGetHereticComponent(user, out var heretic, out _) ||
            heretic.CurrentPath != HereticPath.Rust)
            return;

        args.Result = _ability.TryMakeRustWall(ent.AsNullable(), heretic.PassiveLevel, args.Condition.BreakAlreadyRusted, user);
    }
}
