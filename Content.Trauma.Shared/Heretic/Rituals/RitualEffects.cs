// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Trauma.Shared.Heretic.Components.Ghoul;
using Content.Trauma.Shared.ComplexEffects;
using Content.Trauma.Shared.ComplexEffects.Effects;

namespace Content.Trauma.Shared.Heretic.Rituals;

/// <summary>
/// Same as <see cref="SaveResultComplexEffect"/> but also checks if heretic ritual's limit isn't reached and adds
/// entities to limited output
/// </summary>
public sealed partial class AddToLimitRitualEffect : BaseComplexEffect<AddToLimitRitualEffect>
{
    [DataField(required: true)]
    public string Result;

    public override void RaiseEvent(EntityUid target, IEntityEffectRaiser raiser, float scale, EntityUid? user, bool predicted)
    {
        if (ApplyOn == string.Empty)
            return;

        if (raiser is not ComplexEffectRaiser ritualRaiser)
            return;

        var comp = ritualRaiser.EntMan.GetComponent<LimitedRitualComponent>(ritualRaiser.Raiser);

        var result = new HashSet<EntityUid>();
        foreach (var t in ritualRaiser.GetTargets<EntityUid>(ApplyOn))
        {
            if (comp.LimitedOutput.Count >= comp.Limit)
                break;

            if (!ritualRaiser.TryConditions(t, IndividualConditions, user))
                continue;

            comp.LimitedOutput.Add(t);
            result.Add(t);
        }

        if (result.Count == 0)
            return;

        ritualRaiser.SaveResult(Result, result);
        ritualRaiser.EntMan.Dirty(ritualRaiser.Raiser, comp);
    }
}

/// <summary>
/// Gibs the target, and adds knowledge and objective progress to heretic
/// </summary>
public sealed partial class SacrificeEffect : BaseComplexEffect<SacrificeEffect>
{
    [DataField]
    public EntProtoId SacrificeObjective = "HereticSacrificeObjective";

    [DataField]
    public EntProtoId SacrificeHeadObjective = "HereticSacrificeHeadObjective";
}

/// <summary>
/// Locates limited output around the origin, with distance to origin more than MinRange,
/// saves the closest one as Result
/// </summary>
public sealed partial class FindLostLimitedOutputEffect : BaseComplexEffect<FindLostLimitedOutputEffect>
{
    [DataField(required: true)]
    public string Result;

    [DataField]
    public float MinRange = 1.5f;
}

/// <summary>
/// Teleports targets to ritual rune
/// </summary>
public sealed partial class TeleportToRuneEffect : BaseComplexEffect<TeleportToRuneEffect>;

/// <summary>
/// Ghoulifies the target
/// </summary>
public sealed partial class GhoulifyEffect : EntityEffectBase<GhoulifyEffect>, IComplexEffectEntry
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

/// <summary>
/// Splits ingredients required for heretic ritual
/// </summary>
public sealed partial class SplitIngredientsRitualEffect : EntityEffectBase<SplitIngredientsRitualEffect>, IComplexEffectEntry
{
    [DataField(required: true)]
    public string InputTargets;
}
