// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.EntityConditions;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Localizations;

namespace Content.Trauma.Shared.EntityConditions;

/// <summary>
/// Requires that the target entity is a humanoid of a given species.
/// </summary>
public sealed partial class SpeciesCondition : EntityConditionBase<SpeciesCondition>
{
    /// <summary>
    /// The species to check.
    /// </summary>
    [DataField(required: true)]
    public HashSet<ProtoId<SpeciesPrototype>> Species = default!;

    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
    {
        var formatted = ContentLocalizationManager.FormatListToOr(Species.Select(x => prototype.Index(x).Name).ToList());
        return Loc.GetString("entity-condition-guidebook-is-species", ("species", formatted));
    }
}

public sealed partial class SpeciesConditionSystem : EntityConditionSystem<HumanoidProfileComponent, SpeciesCondition>
{
    protected override void Condition(Entity<HumanoidProfileComponent> ent, ref EntityConditionEvent<SpeciesCondition> args)
    {
        args.Result = args.Condition.Species.Contains(ent.Comp.Species);
    }
}
