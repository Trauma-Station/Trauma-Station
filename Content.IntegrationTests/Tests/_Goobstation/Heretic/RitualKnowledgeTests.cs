// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Shared.Whitelist;
using Content.Trauma.Shared.EntityConditions;
using Content.Trauma.Shared.Heretic.Components.Side;
using Content.Trauma.Shared.Heretic.Rituals;

namespace Content.IntegrationTests.Tests._Goobstation.Heretic;

[TestFixture]
public sealed partial class RitualKnowledgeTests : GameTest
{
    [SidedDependency(Side.Server)] private EntityWhitelistSystem _whitelist = default!;

    private static readonly ProtoId<EntityCategoryPrototype> Category = "HereticRituals";

    /// <summary>
    /// Verifies that for every nested entity condition which is used for heretic ritual ingredients,
    /// there exists an entity that passes it
    /// Only works for WhitelistCondition, which is most common one anyway
    /// Also checks that every ritual ingredient condition has FailMessage defined
    /// </summary>
    [Test]
    public async Task ValidateTagsHaveItems()
    {
        if (!SProtoMan.TryGetEntityPrototypesByCategory(Category, out var rituals))
            return;

        var ingredients = new Dictionary<ProtoId<EntityConditionPrototype>, WhitelistCondition>();

        var ritualName = SEntMan.ComponentFactory.CompName<HereticRitualComponent>();
        var knowledgeRitualName = SEntMan.ComponentFactory.CompName<HereticKnowledgeRitualComponent>();

        foreach (var proto in rituals)
        {
            if (proto.Abstract)
                continue;

            Assert.That(proto.TryComp(ritualName, out HereticRitualComponent ritual),
                $"{proto.ID} has {Category.Id} category while missing HereticRitualComponent");

            foreach (var effect in ritual.Effects)
            {
                if (effect.Conditions is not { } conditions)
                    continue;

                foreach (var cond in conditions)
                {
                    if (cond is not ProcessIngredientsCondition ingCond)
                        continue;

                    foreach (var ingredient in ingCond.Ingredients.Keys)
                    {
                        VerifyIngredientCondition(ingredient);
                    }
                }
            }

            if (!proto.TryComp(knowledgeRitualName, out HereticKnowledgeRitualComponent knowledgeRitual))
                continue;

            foreach (var datasetId in knowledgeRitual.Datasets.Keys)
            {
                var dataset = SProtoMan.Index(datasetId);
                foreach (var ingredient in dataset.Values)
                {
                    VerifyIngredientCondition(ingredient);
                }
            }

            return;

            bool VerifyIngredientCondition(string id)
            {
                if (!SProtoMan.Resolve<EntityConditionPrototype>(id, out var cond))
                    return false;

                Assert.That(cond.Condition.FailMessage,
                    Is.Not.Null,
                    $"Entity condition {cond} is used for heretic ritual ingredients but doesn't have FailMessage defined");

                // The problem here is that we check entity prototypes, not entities themselves,
                // can only check whitelist this way without spawning any entities
                if (cond.Condition is not WhitelistCondition whitelistCond)
                    return false;

                ingredients[id] = whitelistCond;
                return true;
            }
        }

        // TODO: this can still contain completely unobtainable entities
        foreach (var proto in SProtoMan.EnumeratePrototypes<EntityPrototype>())
        {
            foreach (var (id, cond) in ingredients)
            {
                if (!_whitelist.CheckBoth(proto, cond.Blacklist, cond.Whitelist))
                    continue;

                ingredients.Remove(id);
            }

            if (ingredients.Count == 0)
                return;
        }

        Assert.That(ingredients,
            Is.Empty,
            $"The following ritual ingredient whitelist conditions are not passed by any available entities: {string.Join(", ", ingredients.Keys)}");
    }
}
