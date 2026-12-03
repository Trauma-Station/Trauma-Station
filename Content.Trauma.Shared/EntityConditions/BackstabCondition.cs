// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Trauma.Shared.BackStab;

namespace Content.Trauma.Shared.EntityConditions;

/// <summary>
/// Checks if user is behind the entity
/// <see cref="BackStabSystem"/>
/// </summary>
public sealed partial class BackstabCondition : EntityConditionBase<BackstabCondition>
{
    [DataField]
    public Angle Tolerance = Angle.FromDegrees(45d);

    [DataField]
    public bool ShowPopup = true;

    [DataField]
    public bool PlaySound = true;

    [DataField]
    public bool AlwaysBackstabLaying = true;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
    {
        return string.Empty;
    }
}

public sealed partial class BackstabConditionSystem : EntityConditionSystem<TransformComponent, BackstabCondition>
{
    [Dependency] private BackStabSystem _backStab = default!;

    protected override void Condition(Entity<TransformComponent> ent, ref EntityConditionEvent<BackstabCondition> args)
    {
        if (args.SourceEnt is not { } user)
            return;

        args.Result = _backStab.TryBackstab(ent,
            user,
            args.Condition.Tolerance,
            args.Condition.ShowPopup,
            args.Condition.PlaySound,
            args.Condition.AlwaysBackstabLaying);
    }
}
