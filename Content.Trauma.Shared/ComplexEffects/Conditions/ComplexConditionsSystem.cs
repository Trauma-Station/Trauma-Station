// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;

namespace Content.Trauma.Shared.ComplexEffects.Conditions;

public sealed partial class ComplexConditionsSystem : EntitySystem
{
    [Dependency] private ComplexEffectRaiserSystem _raiser = default!;

    [SubscribeLocalEvent]
    private void OnConditions(Entity<TransformComponent> ent, ref ComplexConditionEvent<ConditionsComplexCondition> args)
    {
        EntityCondition? failed = null;

        args.Result = args.Condition.RequireAll
            ? _raiser.TryConditions(ent, args.Condition.Conditions, args.Raiser, args.User, out failed)
            : _raiser.AnyCondition(ent, args.Condition.Conditions, args.Raiser, args.User);

        if (failed?.FailMessage is { } msg)
            args.Raiser.Comp.Blackboard[args.Condition.OutputFailString] = Loc.GetString(msg);
    }

    [SubscribeLocalEvent]
    private void OnNested(Entity<TransformComponent> ent, ref ComplexConditionEvent<NestedComplexCondition> args)
    {
        args.Result = _raiser.TryCondition(ent, args.Condition.Proto, args.Raiser, args.User);
    }
}
