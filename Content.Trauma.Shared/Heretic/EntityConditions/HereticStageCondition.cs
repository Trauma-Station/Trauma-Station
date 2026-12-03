// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.EntityConditions;

/// <summary>
/// Checks if entity is heretic of certain path/stage/passive level
/// </summary>
public sealed partial class HereticStageCondition : EntityConditionBase<HereticStageCondition>
{
    [DataField]
    public HereticPath? RequiredPath;

    [DataField]
    public int MinPathStage;

    [DataField]
    public int MaxPathStage = 10;

    [DataField]
    public int MinPassiveLevel;

    [DataField]
    public int MaxPassiveLevel = 3;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class HereticStageConditionSystem : EntityConditionSystem<MetaDataComponent, HereticStageCondition>
{
    [Dependency] private SharedHereticSystem _heretic = default!;

    protected override void Condition(Entity<MetaDataComponent> ent, ref EntityConditionEvent<HereticStageCondition> args)
    {
        if (!_heretic.TryGetHereticComponent(ent.Owner, out var heretic, out _))
            return;

        var c = args.Condition;

        args.Result = (c.RequiredPath is not { } requiredPath || heretic.CurrentPath == requiredPath) &&
                       heretic.PathStage >= c.MinPathStage && heretic.PathStage <= c.MaxPathStage &&
                       heretic.PassiveLevel >= c.MinPassiveLevel && heretic.PassiveLevel <= c.MaxPassiveLevel;
    }
}
