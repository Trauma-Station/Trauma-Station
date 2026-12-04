// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.EntityConditions;

/// <summary>
/// Checks if entity is heretic's (SourceEnt's) target
/// </summary>
public sealed partial class IsHereticTargetCondition : EntityConditionBase<IsHereticTargetCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class IsHereticTargetConditionSystem : EntityConditionSystem<MetaDataComponent, IsHereticTargetCondition>
{
    [Dependency] private SharedHereticSystem _heretic = default!;

    protected override void Condition(Entity<MetaDataComponent> ent, ref EntityConditionEvent<IsHereticTargetCondition> args)
    {
        if (args.SourceEnt is not { } user || !_heretic.TryGetHereticComponent(user, out var heretic, out var mind))
            return;

        args.Result = _heretic.IsSacrificeTarget((mind, heretic), ent);
    }
}
