// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text;
using Content.Shared.Stacks;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.Ghoul;
using Content.Trauma.Shared.Heretic.Components.Side;

namespace Content.Trauma.Shared.Heretic.Rituals;

public abstract partial class SharedHereticRitualSystem
{
    [SubscribeLocalEvent]
    private void OnFleshGhoulLimitCheck(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<FleshGhoulLimitCondition> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid user) ||
            !TryGetValue(args.Ritual, Mind, out EntityUid mind) ||
            !TryComp(mind, out FleshHereticMindComponent? fleshMind))
            return;

        fleshMind.Ghouls = fleshMind.Ghouls.Where(Exists).ToList();
        args.Result = fleshMind.Ghouls.Count < fleshMind.GhoulLimit;

        // Below we kill 1 existing ghoul that is ssd to free up the limit
        // This _net check WILL cause misspredicts if any ghoul is successfully killed, but it is checking for
        // player sessions which client doesn't see anyway
        if (args.Result || _net.IsClient)
            return;

        if (fleshMind.Ghouls.Any(x => _ghoul.TryKillAndDeconvertInactiveGhoul(x)))
            args.Result = fleshMind.Ghouls.Count < fleshMind.GhoulLimit;

        if (!args.Result)
            _popup.PopupEntity(Loc.GetString("heretic-ritual-fail-ghoul-limit"), user, user);
    }

    [SubscribeLocalEvent]
    private void OnRustWall(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<TryMakeRustWallCondition> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid user) ||
            !TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        args.Result = _ability.TryMakeRustWall(ent, user, heretic, args.Condition.RustStrengthOverride);
    }

    [SubscribeLocalEvent]
    private void OnBackstab(Entity<TransformComponent> ent, ref HereticRitualConditionEvent<BackstabCondition> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid user))
            return;

        args.Result = _backStab.TryBackstab(ent,
            user,
            args.Condition.Tolerance,
            args.Condition.ShowPopup,
            args.Condition.PlaySound,
            args.Condition.AlwaysBackstabLaying);
    }

    [SubscribeLocalEvent]
    private void OnMinLevel(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<HereticMinPassiveLevelCondition> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        args.Result = heretic.PassiveLevel >= args.Condition.MinLevel;
    }

    [SubscribeLocalEvent]
    private void OnMinStage(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<HereticMinStageCondition> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        args.Result = heretic.PathStage >= args.Condition.MinStage;
    }

    [SubscribeLocalEvent]
    private void OnLimitedCondition(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<IsLimitedOutputCondition> args)
    {
        args.Result = _limitQuery.CompOrNull(args.Ritual)?.LimitedOutput.Contains(ent.Owner) is true;
    }

    [SubscribeLocalEvent]
    private void OnApplyConditions(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<ConditionsRitualCondition> args)
    {
        args.Result = args.Condition.RequireAll
            ? _effects.TryConditions(ent, args.Condition.Conditions, args.Ritual)
            : _effects.AnyCondition(ent, args.Condition.Conditions, args.Ritual);
    }

    [SubscribeLocalEvent]
    private void OnApplySequence(Entity<HereticRitualComponent> ent,
        ref HereticRitualConditionEvent<TryApplyEffectSequenceCondition> args)
    {
        TryGetValue(args.Ritual, Performer, out EntityUid? user);

        args.Result = _effects.TryEffects(ent,
            ent.Comp.Effects.Skip(args.Condition.From).Take(args.Condition.To - args.Condition.From),
            args.Ritual,
            user);
    }

    [SubscribeLocalEvent]
    private void OnObjectivesComplete(Entity<HereticComponent> ent,
        ref HereticRitualConditionEvent<ObjectivesCompleteCondition> args)
    {
        args.Result = _heretic.ObjectivesAllowAscension(ent);
    }

    [SubscribeLocalEvent]
    private void OnCanAscend(Entity<HereticComponent> ent, ref HereticRitualConditionEvent<CanAscendCondition> args)
    {
        args.Result = ent.Comp.CanAscend;
    }

    [SubscribeLocalEvent]
    private void OnProcessIngredients(Entity<HereticRitualComponent> ent,
        ref HereticRitualConditionEvent<ProcessIngredientsCondition> args)
    {
        var missingList = new Dictionary<LocId, int>();
        var toDelete = new HashSet<EntityUid>();
        var toSplit = new Dictionary<Entity<StackComponent>, int>();

        var ingredients = CompOrNull<HereticKnowledgeRitualComponent>(ent)?.Ingredients ?? args.Condition.Ingredients;

        var ingredientAmounts = Enumerable.Repeat(0, ingredients.Count).ToList();

        foreach (var look in args.Ritual.Comp.Raiser.GetTargets<EntityUid>(args.Condition.InputTargets))
        {
            for (var i = 0; i < ingredients.Count; i++)
            {
                var ritIng = ingredients[i];
                var compAmount = ingredientAmounts[i];

                if (compAmount >= ritIng.Amount)
                    continue;

                if (!_whitelist.CheckBoth(look, ritIng.Blacklist, ritIng.Whitelist))
                    continue;

                var stack = _stackQuery.CompOrNull(look);
                var amount = stack == null ? 1 : Math.Min(stack.Count, ritIng.Amount - compAmount);

                ingredientAmounts[i] += amount;

                if (stack == null || stack.Count <= amount)
                    toDelete.Add(look);
                else
                    toSplit.Add((look, stack), amount);
            }
        }

        for (var i = 0; i < ingredients.Count; i++)
        {
            var ritIng = ingredients[i];
            var difference = ritIng.Amount - ingredientAmounts[i];
            if (difference > 0)
                missingList.Add(ritIng.Name, difference);
        }

        if (missingList.Count == 0)
        {
            args.Result = true;
            args.Ritual.Comp.Blackboard[args.Condition.DeleteEntitiesKey] = toDelete;
            args.Ritual.Comp.Blackboard[args.Condition.SplitEntitiesKey] = toSplit;
            return;
        }

        var sb = new StringBuilder();
        foreach (var (name, amount) in missingList)
        {
            sb.Append($"{Loc.GetString(name)} x{amount} ");
        }

        sb.Remove(sb.Length - 1, 1);

        var str = Loc.GetString("heretic-ritual-fail-items", ("itemlist", sb.ToString()));
        CancelCondition(args.Ritual, ref args, str);
    }

    [SubscribeLocalEvent]
    private void OnTargetCheck(Entity<TransformComponent> ent, ref HereticRitualConditionEvent<IsTargetCondition> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
        {
            CancelCondition(args.Ritual, ref args);
            return;
        }

        args.Result = IsSacrificeTarget((mind, heretic), ent);
    }
}
