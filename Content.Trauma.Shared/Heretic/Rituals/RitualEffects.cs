// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;
using Content.Shared.Polymorph;
using Content.Shared.Store;
using Content.Shared.Tag;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.Ghoul;

namespace Content.Trauma.Shared.Heretic.Rituals;

public abstract partial class BaseRitualEffect<T> : EntityEffectBase<T>, IHereticRitualEntry
    where T : EntityEffectBase<T>
{
    [DataField]
    public string ApplyOn = string.Empty;

    [DataField]
    public EntityCondition[]? IndividualConditions;

    public override void RaiseEvent(EntityUid target, IEntityEffectRaiser raiser, float scale, EntityUid? user, bool predicted)
    {
        if (raiser is not HereticRitualRaiser ritualRaiser)
            return;

        if (ApplyOn == string.Empty)
        {
            if (ritualRaiser.TryConditions(target, IndividualConditions))
                base.RaiseEvent(target, raiser, scale, user, predicted);
            return;
        }

        foreach (var t in ritualRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (!ritualRaiser.TryConditions(t, IndividualConditions))
                continue;

            base.RaiseEvent(t, raiser, scale, user, predicted);
        }
    }
}

public abstract partial class OutputRitualEffect<T> : BaseRitualEffect<T> where T : BaseRitualEffect<T>
{
    [DataField(required: true)]
    public string Result;
}

public sealed partial class AddToLimitRitualEffect : OutputRitualEffect<AddToLimitRitualEffect>
{
    public override void RaiseEvent(EntityUid target, IEntityEffectRaiser raiser, float scale, EntityUid? user, bool predicted)
    {
        if (ApplyOn == string.Empty)
            return;

        if (raiser is not HereticRitualRaiser ritualRaiser)
            return;

        var comp = ritualRaiser.EntMan.GetComponent<LimitedRitualComponent>(ritualRaiser.Ritual);

        var result = new HashSet<EntityUid>();
        foreach (var t in ritualRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (comp.LimitedOutput.Count >= comp.Limit)
                break;

            if (!ritualRaiser.TryConditions(t, IndividualConditions))
                continue;

            comp.LimitedOutput.Add(t);
            result.Add(t);
        }

        if (result.Count == 0)
            return;

        ritualRaiser.SaveResult(Result, result);
        ritualRaiser.EntMan.Dirty(ritualRaiser.Ritual, comp);
    }
}

public sealed partial class SaveResultRitualEffect : OutputRitualEffect<SaveResultRitualEffect>
{
    public override void RaiseEvent(EntityUid target, IEntityEffectRaiser raiser, float scale, EntityUid? user, bool predicted)
    {
        if (ApplyOn == string.Empty)
            return;

        if (raiser is not HereticRitualRaiser ritualRaiser)
            return;

        var result = new HashSet<EntityUid>();
        foreach (var t in ritualRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (!ritualRaiser.TryConditions(t, IndividualConditions))
                continue;

            result.Add(t);
        }

        ritualRaiser.SaveResult(Result, result);
    }
}

public sealed partial class LookupRitualEffect : OutputRitualEffect<LookupRitualEffect>
{
    [DataField]
    public float Range = 1.5f;

    [DataField]
    public LookupFlags Flags = LookupFlags.Uncontained;
}

public sealed partial class SacrificeEffect : BaseRitualEffect<SacrificeEffect>
{
    [DataField]
    public EntProtoId SacrificeObjective = "HereticSacrificeObjective";

    [DataField]
    public EntProtoId SacrificeHeadObjective = "HereticSacrificeHeadObjective";
}

public sealed partial class EffectsRitualEffect : BaseRitualEffect<EffectsRitualEffect>
{
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;
}

public sealed partial class SpawnRitualEffect : BaseRitualEffect<SpawnRitualEffect>
{
    [DataField]
    public ProtoId<TagPrototype> ForceMinionTag = "ForceHereticMinion";

    [DataField(required: true)]
    public Dictionary<EntProtoId, int> Output;
}

public sealed partial class PathBasedSpawnEffect : BaseRitualEffect<PathBasedSpawnEffect>
{
    [DataField(required: true)]
    public EntProtoId FallbackOutput;

    [DataField(required: true)]
    public Dictionary<HereticPath, EntProtoId> Output;
}

public sealed partial class FindLostLimitedOutputEffect : OutputRitualEffect<FindLostLimitedOutputEffect>
{
    [DataField]
    public float MinRange = 1.5f;
}

public sealed partial class UpdateKnowledgeEffect : BaseRitualEffect<UpdateKnowledgeEffect>
{
    [DataField(required: true)]
    public Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> Knowledge;
}

public sealed partial class RemoveRitualsEffect : BaseRitualEffect<RemoveRitualsEffect>
{
    [DataField(required: true)]
    public List<ProtoId<TagPrototype>> RitualTags = new();
}

public sealed partial class OpenRuneBuiEffect : BaseRitualEffect<OpenRuneBuiEffect>
{
    [DataField(required: true)]
    public Enum Key;
}

public sealed partial class TeleportToRuneEffect : BaseRitualEffect<TeleportToRuneEffect>;

public sealed partial class GhoulifyEffect : EntityEffectBase<GhoulifyEffect>, IHereticRitualEntry
{
    [DataField]
    public bool GiveBlade = true;

    [DataField]
    public float Health = 150f;

    [DataField]
    public bool ChangeAppearance = true;

    [DataField]
    public GhoulDeathBehavior DeathBehavior = GhoulDeathBehavior.Deconvert;
}

public sealed partial class SplitIngredientsRitualEffect : EntityEffectBase<SplitIngredientsRitualEffect>, IHereticRitualEntry
{
    [DataField(required: true)]
    public string InputTargets;
}

// Can't use PolymorphEffect because result entity of polymorph should be saved
public sealed partial class PolymorphRitualEffect : OutputRitualEffect<PolymorphRitualEffect>
{
    [DataField(required: true)]
    public ProtoId<PolymorphPrototype> Polymorph;
}

public sealed partial class IfElseRitualEffect : BaseRitualEffect<IfElseRitualEffect>
{
    [DataField(required: true)]
    public EntityEffect[] EffectsA;

    [DataField(required: true)]
    public EntityCondition[] IfConditions;

    [DataField]
    public EntityEffect[]? EffectsB;

    [DataField]
    public string? SaveResultKey;
}

public sealed partial class NestedRitualEffect : EntityEffectBase<NestedRitualEffect>, IHereticRitualEntry
{
    [DataField(required: true)]
    public ProtoId<EntityEffectPrototype> Proto;
}

public sealed partial class SpawnCosmicField : EntityEffectBase<SpawnCosmicField>, IHereticRitualEntry
{
    [DataField]
    public float Lifetime = 30f;
}

public sealed partial class ResetRustGraspDelayEffect : EntityEffectBase<ResetRustGraspDelayEffect>, IHereticRitualEntry
{
    [DataField]
    public float Multiplier = 1f;
}

public sealed partial class SetBlackboardValuesRitualEffect : EntityEffectBase<SetBlackboardValuesRitualEffect>,
    IHereticRitualEntry
{
    [DataField(required: true)]
    public Dictionary<string, bool> Values;
}

public sealed partial class AddToFleshGhoulLimit : EntityEffectBase<AddToFleshGhoulLimit>, IHereticRitualEntry;

/// <summary>
/// Spawns different items based on the total amount of invocations of the ritual
/// <summary>
public sealed partial class InvocationCountBasedSpawn : BaseRitualEffect<InvocationCountBasedSpawn>
{
    [DataField(required: true)]
    public EntProtoId FallbackOutput;

    [DataField(required: true)]
    public Dictionary<int, EntProtoId> Output;
}

/// <summary>
/// Sends message to target based on total amount of ritual invocations
/// <summary>
public sealed partial class InvocationCountBasedMessage : BaseRitualEffect<InvocationCountBasedMessage>
{
    [DataField]
    public Color Color = Color.Red;
}
