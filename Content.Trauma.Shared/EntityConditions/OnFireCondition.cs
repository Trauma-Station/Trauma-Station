// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Atmos.Components;
using Content.Shared.EntityConditions;

namespace Content.Trauma.Shared.EntityConditions;

/// <summary>
/// Checks if target is on fire
/// <summary>
public sealed partial class OnFireCondition : EntityConditionBase<OnFireCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
    {
        return Loc.GetString("entity-condition-guidebook-on-fire", ("invert", Inverted));
    }
}

public sealed class OnFireConditionSystem : EntityConditionSystem<FlammableComponent, OnFireCondition>
{
    protected override void Condition(Entity<FlammableComponent> entity, ref EntityConditionEvent<OnFireCondition> args)
    {
        args.Result = entity.Comp.OnFire;
    }
}
