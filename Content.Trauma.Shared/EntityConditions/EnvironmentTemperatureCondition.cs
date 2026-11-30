// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Atmos;
using Content.Shared.EntityConditions;
using Content.Trauma.Shared.Heretic.Components;

namespace Content.Trauma.Shared.EntityConditions;

/// <summary>
/// Checks if <see cref="TemperatureTrackerComponent"/> temperature is less than Threshold
/// <summary>
public sealed partial class EnvironmentTemperatureCondition : EntityConditionBase<EnvironmentTemperatureCondition>
{
    [DataField]
    public float Threshold = Atmospherics.T0C;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
    {
        return Loc.GetString("entity-condition-guidebook-environment-temperature",
            ("invert", Inverted),
            ("threshold", Threshold));
    }
}

public sealed class EnvironmentTemperatureConditionSystem : EntityConditionSystem<TemperatureTrackerComponent, EnvironmentTemperatureCondition>
{
    protected override void Condition(Entity<TemperatureTrackerComponent> entity,
        ref EntityConditionEvent<EnvironmentTemperatureCondition> args)
    {
        args.Result = entity.Comp.Temperature < args.Condition.Threshold;
    }
}
