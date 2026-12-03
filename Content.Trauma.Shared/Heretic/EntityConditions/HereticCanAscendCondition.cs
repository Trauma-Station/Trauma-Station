// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Trauma.Shared.Heretic.Components;

namespace Content.Trauma.Shared.Heretic.EntityConditions;

/// <summary>
/// Checks if mind (heretic) can ascend
/// </summary>
public sealed partial class HereticCanAscendCondition : EntityConditionBase<HereticCanAscendCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class HereticCanAscendConditionSystem : EntityConditionSystem<HereticComponent, HereticCanAscendCondition>
{
    protected override void Condition(Entity<HereticComponent> ent, ref EntityConditionEvent<HereticCanAscendCondition> args)
    {
        args.Result = ent.Comp.CanAscend;
    }
}
