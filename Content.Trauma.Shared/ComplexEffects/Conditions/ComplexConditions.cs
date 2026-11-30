// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.EntityConditions;
using Content.Shared.EntityConditions.Conditions;
using Content.Trauma.Shared.Heretic.Rituals;

namespace Content.Trauma.Shared.ComplexEffects.Conditions;

/// <summary>
/// Base complex entity condition,
/// inherit from this if you want your entity condition to be applied on multiple (or single) entities using ApplyOn key defined in yaml
/// ApplyOn - blackboard key which we use to get entities to apply entity effect event on,
/// empty means apply on same target this effect is being applied to
/// </summary>
public abstract partial class BaseComplexCondition<T> : EntityConditionBase<T>, IComplexEffectEntry
    where T : EntityConditionBase<T>
{
    [DataField]
    public string ApplyOn = string.Empty;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;

    public override bool RaiseEvent(EntityUid target, IEntityConditionRaiser raiser, EntityUid? sourceEnt)
    {
        if (ApplyOn == string.Empty || raiser is not ComplexEffectRaiser complexRaiser)
            return base.RaiseEvent(target, raiser, sourceEnt);

        foreach (var t in complexRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (!base.RaiseEvent(t, raiser, sourceEnt))
                return false;
        }

        return true;
    }
}

/// <summary>
/// Counts the number of entities from ApplyOn key, returns false if the number is less than Min
/// If Result is not empty saves resulting entities as Result key
/// Saves Max number of entities as a result, if it's not empty and Max is greater or equal than Min
/// </summary>
public sealed partial class InputCountCondition : BaseComplexCondition<InputCountCondition>
{
    [DataField]
    public int Min;

    [DataField]
    public int Max = -1;

    [DataField]
    public string Result = string.Empty;

    public override bool RaiseEvent(EntityUid target, IEntityConditionRaiser raiser, EntityUid? sourceEnt)
    {
        if (raiser is not ComplexEffectRaiser complexRaiser)
            return false;

        var input = complexRaiser.GetTargets<EntityUid>(ApplyOn).ToHashSet();

        if (Result == string.Empty)
            return input.Count >= Min;

        var toSave = Max >= Min ? input.Take(Max).ToHashSet() : input.ToHashSet();

        if (toSave.Count < Min)
            return false;

        complexRaiser.SaveResult(Result, toSave);
        return true;
    }
}

/// <summary>
/// Tries Conditions on entity using <see cref="ComplexEffectRaiserSystem"/>
/// If RequiredAll = true, saves first failed condition's fail message as OutputFailString
/// </summary>
public sealed partial class ConditionsComplexCondition : BaseComplexCondition<ConditionsComplexCondition>
{
    [DataField]
    public bool RequireAll = true;

    [DataField(required: true)]
    public EntityCondition[] Conditions = default!;

    [DataField]
    public string OutputFailString = SharedHereticRitualSystem.CancelString;
}

/// <summary>
/// Same as <see cref="NestedCondition"/> but uses <see cref="ComplexEffectRaiserSystem"/> instead
/// </summary>
public sealed partial class NestedComplexCondition : EntityConditionBase<NestedComplexCondition>, IComplexEffectEntry
{
    [DataField(required: true)]
    public ProtoId<EntityConditionPrototype> Proto;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => prototype.Index(Proto).Condition.EntityConditionGuidebookText(prototype);
}
