// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Trauma.Shared.ComplexEffects;

namespace Content.Trauma.Shared.Heretic.Rituals;

/// <summary>
/// Looks through entities of InputTarget key
/// if entities are enough to perform the ritual based on Ingredients,
/// saves the ones that should be deleted as DeleteEntitiesKey,
/// and the ones that should be split as SplitEntitiesKey
/// </summary>
public sealed partial class ProcessIngredientsCondition : EntityConditionBase<ProcessIngredientsCondition>, IComplexEffectEntry
{
    /// <summary>
    /// Condition -> amount of items (one stacked or multiple entities) passing to satisfy ingredients condition
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<EntityConditionPrototype>, int> Ingredients = new();

    [DataField]
    public string InputTargets = "Look";

    [DataField]
    public string DeleteEntitiesKey = "Delete";

    [DataField]
    public string SplitEntitiesKey = "Split";

    [DataField]
    public LocId FallbackIngredientName = "heretic-ritual-ingredient-unknown";

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

/// <summary>
/// Applied on heretic ritual, takes entity effects from [From, To) range of ritual effects and tries to apply them,
/// returns true on success
/// Needed to reduce yaml boilerplate in some cases
/// </summary>
public sealed partial class TryApplyEffectSequenceCondition : EntityConditionBase<TryApplyEffectSequenceCondition>, IComplexEffectEntry
{
    [DataField(required: true)]
    public int From;

    [DataField(required: true)]
    public int To;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}
