// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;
using Content.Shared.EntityEffects.Effects;
using Content.Shared.Polymorph;
using Content.Trauma.Shared.EntityEffects;

namespace Content.Trauma.Shared.ComplexEffects.Effects;

/// <summary>
/// Base complex entity effect,
/// inherit from this if you want your entity effect to be applied on multiple (or single) entities using ApplyOn key defined in yaml
/// ApplyOn - blackboard key which we use to get entities to apply entity effect event on,
/// empty means apply on same target this effect is being applied to
/// IndividualConditions - entity conditions individually applied to entities, can skip raising event if conditions fail
/// Applies EntityEffect's Conditions normally before any logic
/// </summary>
public abstract partial class BaseComplexEffect<T> : EntityEffectBase<T>, IComplexEffectEntry
    where T : EntityEffectBase<T>
{
    [DataField]
    public string ApplyOn = string.Empty;

    [DataField]
    public EntityCondition[]? IndividualConditions;

    public override void RaiseEvent(EntityUid target, IEntityEffectRaiser raiser, float scale, EntityUid? user, bool predicted)
    {
        if (raiser is not ComplexEffectRaiser complexRaiser)
            return;

        if (ApplyOn == string.Empty)
        {
            if (complexRaiser.TryConditions(target, IndividualConditions, user))
                base.RaiseEvent(target, raiser, scale, user, predicted);
            return;
        }

        foreach (var t in complexRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (!complexRaiser.TryConditions(t, IndividualConditions, user))
                continue;

            base.RaiseEvent(t, raiser, scale, user, predicted);
        }
    }
}

/// <summary>
/// Saves entities matching IndividualConditions from ApplyOn to Result
/// </summary>
public sealed partial class SaveResultComplexEffect : BaseComplexEffect<SaveResultComplexEffect>
{
    [DataField(required: true)]
    public string Result;

    public override void RaiseEvent(EntityUid target, IEntityEffectRaiser raiser, float scale, EntityUid? user, bool predicted)
    {
        if (ApplyOn == string.Empty)
            return;

        if (raiser is not ComplexEffectRaiser complexRaiser)
            return;

        var result = new HashSet<EntityUid>();
        foreach (var t in complexRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (!complexRaiser.TryConditions(t, IndividualConditions, user))
                continue;

            result.Add(t);
        }

        complexRaiser.SaveResult(Result, result);
    }
}

/// <summary>
/// Performs a lookup of entities and saves them to Result as HashSet<EntityUid>
/// </summary>
public sealed partial class LookupComplexEffect : BaseComplexEffect<LookupComplexEffect>
{
    [DataField(required: true)]
    public string Result;

    [DataField]
    public float Range = 1.5f;

    [DataField]
    public LookupFlags Flags = LookupFlags.Uncontained;
}

/// <summary>
/// Applies entitiy effects on targets through <see cref="ComplexEffectSystem"/>
/// </summary>
public sealed partial class EffectsComplexEffect : BaseComplexEffect<EffectsComplexEffect>
{
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;
}

/// <summary>
/// Spawns a number of entities
/// Raises <see cref="ComplexEffectSpawnedEvent"/> on raiser after spawning an entity
/// </summary>
public sealed partial class SpawnComplexEffect : BaseComplexEffect<SpawnComplexEffect>
{
    /// <summary>
    /// Entity -> amount to spawn
    /// </summary>
    [DataField(required: true)]
    public Dictionary<EntProtoId, int> Output;
}

/// <summary>
/// Polymorphs target and saves the resulting polymorphed entity as Result key
/// </summary>
public sealed partial class PolymorphComplexEffect : BaseComplexEffect<PolymorphComplexEffect>
{
    [DataField(required: true)]
    public string Result;

    [DataField(required: true)]
    public ProtoId<PolymorphPrototype> Polymorph;
}

/// <summary>
/// Same as <see cref="NestedEffect"/> but complex
/// </summary>
public sealed partial class NestedComplexEffect : EntityEffectBase<NestedComplexEffect>, IComplexEffectEntry
{
    [DataField(required: true)]
    public ProtoId<EntityEffectPrototype> Proto;
}

/// <summary>
/// Sets boolean values to effect raiser's blackboard keys
/// </summary>
public sealed partial class SetBlackboardValuesComplexEffect : EntityEffectBase<SetBlackboardValuesComplexEffect>,
    IComplexEffectEntry
{
    [DataField(required: true)]
    public Dictionary<string, bool> Values;
}

/// <summary>
/// <see cref="IfElse"/> byt complex
/// </summary>
public sealed partial class IfElseComplexEffect : EntityEffectBase<IfElseComplexEffect>, IComplexEffectEntry
{
    /// <summary>
    /// Condition that must be true for <see cref="TrueEffects"/> to be applied.
    /// </summary>
    [DataField(required: true)]
    public EntityCondition Condition = default!;

    [DataField(required: true)]
    public EntityEffect[] TrueEffects = default!;

    [DataField(required: true)]
    public EntityEffect[] FalseEffects = default!;
}
