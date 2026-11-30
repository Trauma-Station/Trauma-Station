// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.EntityConditions;
using Content.Shared.Popups;
using Content.Trauma.Shared.Heretic.Components.Ghoul;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.EntityConditions;

/// <summary>
/// Checks if flesh heretic mind can support more ghouls
/// If it can't, tries to free up the limit by killing ssd ghouls
/// </summary>
public sealed partial class FleshGhoulLimitCondition : EntityConditionBase<FleshGhoulLimitCondition>
{
    public override string EntityConditionGuidebookText(IPrototypeManager prototype)
        => string.Empty;
}

public sealed partial class FleshGhoulLimitConditionSystem : EntityConditionSystem<FleshHereticMindComponent, FleshGhoulLimitCondition>
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedGhoulSystem _ghoul = default!;

    protected override void Condition(Entity<FleshHereticMindComponent> ent, ref EntityConditionEvent<FleshGhoulLimitCondition> args)
    {
        ent.Comp.Ghouls = ent.Comp.Ghouls.Where(Exists).ToList();
        args.Result = ent.Comp.Ghouls.Count < ent.Comp.GhoulLimit;

        // Below we kill 1 existing ghoul that is ssd to free up the limit
        // This _net check WILL cause misspredicts if any ghoul is successfully killed, but it is checking for
        // player sessions which client doesn't see anyway
        if (args.Result || _net.IsClient)
            return;

        if (ent.Comp.Ghouls.Any(x => _ghoul.TryKillAndDeconvertInactiveGhoul(x)))
            args.Result = ent.Comp.Ghouls.Count < ent.Comp.GhoulLimit;

        if (!args.Result && args.SourceEnt is { } user)
            _popup.PopupEntity(Loc.GetString("heretic-ritual-fail-ghoul-limit"), user, user);
    }
}
