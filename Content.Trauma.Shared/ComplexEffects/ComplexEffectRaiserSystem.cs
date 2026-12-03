// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;

namespace Content.Trauma.Shared.ComplexEffects;

public sealed partial class ComplexEffectRaiserSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnStartup(Entity<ComplexEffectRaiserComponent> ent, ref ComponentStartup args)
    {
        ent.Comp.Raiser = new ComplexEffectRaiser(EntityManager, this, ent);
    }

    public void ApplyEffect(EntityUid target, EntityEffect effect, Entity<ComplexEffectRaiserComponent> raiser, EntityUid? user)
    {
        effect.RaiseEvent(target, raiser.Comp.Raiser, 1f, user);
    }

    public bool TryApplyEffect(EntityUid target,
        EntityEffect effect,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user)
    {
        return TryApplyEffect(target, effect, raiser, user, out _);
    }

    public bool TryApplyEffect(EntityUid target,
        EntityEffect effect,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user,
        [NotNullWhen(false)] out EntityCondition? failedCondition)
    {
        if (!TryConditions(target, effect.Conditions, raiser, user, out failedCondition))
            return false;

        ApplyEffect(target, effect, raiser, user);
        return true;
    }

    public void ApplyEffects(EntityUid target,
        EntityEffect[] effects,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user)
    {
        foreach (var effect in effects)
        {
            TryApplyEffect(target, effect, raiser, user);
        }
    }

    public bool TryCondition(EntityUid uid, EntityCondition condition, Entity<ComplexEffectRaiserComponent> raiser, EntityUid? user)
    {
        return condition.Inverted != condition.RaiseEvent(uid, raiser.Comp.Raiser, user);
    }

    public bool AnyCondition(EntityUid target, EntityCondition[]? conditions, Entity<ComplexEffectRaiserComponent> raiser, EntityUid? user)
    {
        if (conditions == null)
            return true;

        foreach (var condition in conditions)
        {
            if (TryCondition(target, condition, raiser, user))
                return true;
        }

        return false;
    }

    public bool TryConditions(EntityUid target,
        EntityCondition[]? conditions,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user)
    {
        if (conditions == null)
            return true;

        foreach (var condition in conditions)
        {
            if (!TryCondition(target, condition, raiser, user))
                return false;
        }

        return true;
    }

    public bool TryConditions(EntityUid target,
        EntityCondition[]? conditions,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user,
        [NotNullWhen(false)] out EntityCondition? failed)
    {
        failed = null;

        if (conditions == null)
            return true;

        foreach (var condition in conditions)
        {
            if (TryCondition(target, condition, raiser, user))
                continue;

            failed = condition;
            return false;
        }

        return true;
    }

    public bool TryEffects(EntityUid target,
        IEnumerable<EntityEffect> effects,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user)
    {
        return TryEffects(target, effects, raiser, user, out _);
    }

    public bool TryEffects(EntityUid target,
        IEnumerable<EntityEffect> effects,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user,
        [NotNullWhen(false)] out EntityCondition? failedCondition)
    {
        failedCondition = null;

        foreach (var effect in effects)
        {
            if (!TryApplyEffect(target, effect, raiser, user, out failedCondition))
                return false;
        }

        return true;
    }

    public void TryApplyEffect(EntityUid target,
        [ForbidLiteral] ProtoId<EntityEffectPrototype> id,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user)
    {
        var proto = ProtoMan.Index(id);
        if (TryConditions(target, proto.Conditions, raiser, user))
            ApplyEffects(target, proto.Effects, raiser, user);
    }

    public bool TryCondition(EntityUid target,
        [ForbidLiteral] ProtoId<EntityConditionPrototype> id,
        Entity<ComplexEffectRaiserComponent> raiser,
        EntityUid? user)
    {
        var proto = ProtoMan.Index(id);
        return TryCondition(target, proto.Condition, raiser, user);
    }

    public bool TryGetValue<T>(Entity<ComplexEffectRaiserComponent> ent, string key, [NotNullWhen(true)] out T? value)
    {
        if (ent.Comp.Blackboard.TryGetValue(key, out var val))
        {
            value = (T) val;
            return true;
        }

        value = default;
        return false;
    }
}

public sealed class ComplexEffectRaiser(
    IEntityManager entMan,
    ComplexEffectRaiserSystem sys,
    Entity<ComplexEffectRaiserComponent> raiser)
    : IEntityEffectRaiser, IEntityConditionRaiser
{
    public Entity<ComplexEffectRaiserComponent> Raiser => raiser;
    public IEntityManager EntMan => entMan;

    public void RaiseEffectEvent<T>(EntityUid target, T effect, float scale, EntityUid? user, bool predicted)
        where T : EntityEffectBase<T>
    {
        if (effect is not IComplexEffectEntry)
        {
            var ev = new EntityEffectEvent<T>(effect, scale, user, predicted);
            entMan.EventBus.RaiseLocalEvent(target, ref ev);
            return;
        }

        var raiserEv = new ComplexEffectEvent<T>(effect, raiser, user, predicted);
        entMan.EventBus.RaiseLocalEvent(target, ref raiserEv);
    }

    public bool RaiseConditionEvent<T>(EntityUid target, T condition, EntityUid? sourceEnt) where T : EntityConditionBase<T>
    {
        if (condition is not IComplexEffectEntry)
        {
            var ev = new EntityConditionEvent<T>(condition, sourceEnt);
            entMan.EventBus.RaiseLocalEvent(target, ref ev);
            return ev.Result;
        }

        var raiserEv = new ComplexConditionEvent<T>(condition, raiser, sourceEnt);
        entMan.EventBus.RaiseLocalEvent(target, ref raiserEv);
        return raiserEv.Result;
    }

    public IEnumerable<T> GetTargets<T>(string applyOn)
    {
        if (!raiser.Comp.Blackboard.TryGetValue(applyOn, out var result))
            yield break;

        switch (result)
        {
            case T newTarget:
                yield return newTarget;
                break;
            case IEnumerable<T> uids:
            {
                foreach (var uid in uids)
                {
                    yield return uid;
                }

                break;
            }
        }
    }

    public void SaveResult(string key, object result)
    {
        raiser.Comp.Blackboard[key] = result;
    }

    public bool TryConditions(EntityUid uid, EntityCondition[]? conditions, EntityUid? user)
    {
        return sys.TryConditions(uid, conditions, raiser, user);
    }
}

public interface IComplexEffectEntry;
