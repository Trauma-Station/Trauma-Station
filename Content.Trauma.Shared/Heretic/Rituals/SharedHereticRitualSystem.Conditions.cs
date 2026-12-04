// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text;
using Content.Shared.EntityConditions;
using Content.Shared.Stacks;
using Content.Trauma.Shared.ComplexEffects;
using Content.Trauma.Shared.Heretic.Components.Side;

namespace Content.Trauma.Shared.Heretic.Rituals;

public abstract partial class SharedHereticRitualSystem
{
    [SubscribeLocalEvent]
    private void OnApplySequence(Entity<HereticRitualComponent> ent, ref ComplexConditionEvent<TryApplyEffectSequenceCondition> args)
    {
        args.Result = _raiser.TryEffects(ent,
            ent.Comp.Effects.Skip(args.Condition.From).Take(args.Condition.To - args.Condition.From),
            args.Raiser,
            args.User,
            out var failed);

        if (failed?.FailMessage is { } msg)
            args.Raiser.Comp.Blackboard[CancelString] = Loc.GetString(msg);
    }

    [SubscribeLocalEvent]
    private void OnProcessIngredients(Entity<HereticRitualComponent> ent, ref ComplexConditionEvent<ProcessIngredientsCondition> args)
    {
        var missingList = new Dictionary<LocId, int>();
        var toDelete = new HashSet<EntityUid>();
        var toSplit = new Dictionary<Entity<StackComponent>, int>();

        var ingredients = CompOrNull<HereticKnowledgeRitualComponent>(ent)?.Ingredients ?? args.Condition.Ingredients;

        var ingredientAmounts = new Dictionary<ProtoId<EntityConditionPrototype>, int>(ingredients.Count);

        foreach (var look in args.Raiser.Comp.Raiser.GetTargets<EntityUid>(args.Condition.InputTargets))
        {
            foreach (var (cond, amount) in ingredients)
            {
                var compAmount = ingredientAmounts.GetOrNew(cond);

                if (compAmount >= amount)
                    continue;

                if (!_conditions.TryCondition(look, cond, args.User))
                    continue;

                var stack = _stackQuery.CompOrNull(look);
                var finalAmount = stack == null ? 1 : Math.Min(stack.Count, amount - compAmount);

                ingredientAmounts[cond] += finalAmount;

                if (stack == null || stack.Count <= finalAmount)
                    toDelete.Add(look);
                else
                    toSplit.Add((look, stack), finalAmount);
            }
        }

        foreach (var (cond, amount) in ingredients)
        {
            var difference = amount - ingredientAmounts[cond];
            if (difference > 0)
                missingList.Add(ProtoMan.Index(cond).Condition.FailMessage ?? args.Condition.FallbackIngredientName, difference);
        }

        if (missingList.Count == 0)
        {
            args.Result = true;
            args.Raiser.Comp.Blackboard[args.Condition.DeleteEntitiesKey] = toDelete;
            args.Raiser.Comp.Blackboard[args.Condition.SplitEntitiesKey] = toSplit;
            return;
        }

        var sb = new StringBuilder();
        foreach (var (name, amount) in missingList)
        {
            sb.Append($"{Loc.GetString(name)} x{amount} ");
        }

        sb.Remove(sb.Length - 1, 1);

        args.Raiser.Comp.Blackboard[CancelString] = Loc.GetString("heretic-ritual-fail-items", ("itemlist", sb.ToString()));
    }
}
