// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Polymorph.Systems;

namespace Content.Trauma.Shared.ComplexEffects.Effects;

public sealed partial class ComplexEffectsSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ComplexEffectRaiserSystem _raiser = default!;
    [Dependency] private SharedPolymorphSystem _polymorph = default!;

    [SubscribeLocalEvent]
    private void OnLookup(Entity<TransformComponent> ent, ref ComplexEffectEvent<LookupComplexEffect> args)
    {
        if (_raiser.TryGetValue(args.Raiser, args.Effect.Result, out HashSet<EntityUid>? existing))
            _lookup.GetEntitiesInRange(ent, args.Effect.Range, existing, args.Effect.Flags);
        else
            args.Raiser.Comp.Blackboard[args.Effect.Result] = _lookup.GetEntitiesInRange(ent, args.Effect.Range, args.Effect.Flags);
    }

    [SubscribeLocalEvent]
    private void OnEffects(Entity<TransformComponent> ent, ref ComplexEffectEvent<EffectsComplexEffect> args)
    {
        _raiser.ApplyEffects(ent, args.Effect.Effects, args.Raiser, args.User);
    }

    [SubscribeLocalEvent]
    private void OnSpawn(Entity<TransformComponent> ent, ref ComplexEffectEvent<SpawnComplexEffect> args)
    {
        foreach (var (obj, amount) in args.Effect.Output)
        {
            for (var i = 0; i < amount; i++)
            {
                var spawned = PredictedSpawnAtPosition(obj, ent.Comp.Coordinates);

                var ev = new ComplexEffectSpawnedEvent(spawned, args.User, args.Raiser);
                RaiseLocalEvent(args.Raiser, ref ev);
                if (!ev.CanSpawnMore)
                    return;
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnPolymorph(Entity<TransformComponent> ent,
        ref ComplexEffectEvent<PolymorphComplexEffect> args)
    {
        if (_polymorph.PolymorphEntity(ent, args.Effect.Polymorph) is not { } newUid)
            return;

        if (_raiser.TryGetValue(args.Raiser, args.Effect.Result, out HashSet<EntityUid>? result))
            result.Add(newUid);
        else
            args.Raiser.Comp.Blackboard.Add(args.Effect.Result, new HashSet<EntityUid>() { newUid });
    }

    [SubscribeLocalEvent]
    private void OnNested(Entity<TransformComponent> ent, ref ComplexEffectEvent<NestedComplexEffect> args)
    {
        _raiser.TryApplyEffect(ent, args.Effect.Proto, args.Raiser, args.User);
    }

    [SubscribeLocalEvent]
    private void OnBlackboard(Entity<TransformComponent> ent, ref ComplexEffectEvent<SetBlackboardValuesComplexEffect> args)
    {
        foreach (var (key, value) in args.Effect.Values)
        {
            args.Raiser.Comp.Blackboard[key] = value;
        }
    }

    [SubscribeLocalEvent]
    private void OnIfElse(Entity<TransformComponent> ent, ref ComplexEffectEvent<IfElseComplexEffect> args)
    {
        var e = args.Effect;
        var cond = _raiser.TryCondition(ent, e.Condition, args.Raiser, args.User);
        var effects = cond ? e.TrueEffects : e.FalseEffects;
        _raiser.ApplyEffects(ent, effects, args.Raiser, args.User);
    }
}
