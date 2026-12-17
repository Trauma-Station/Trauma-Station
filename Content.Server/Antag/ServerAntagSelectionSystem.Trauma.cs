using Content.Server.GameTicking.Rules.Components;
using Content.Shared.Antag.Components;
using Content.Shared.Preferences;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using System.Linq;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;

namespace Content.Server.Antag;

public sealed partial class ServerAntagSelectionSystem
{
    [Dependency] private EntityQuery<AntagSelectionComponent> _query = default!;

    public override Entity<AntagSelectionComponent>? ForceGetGameRuleEnt([ForbidLiteral] EntProtoId id, [ForbidLiteral] CompName comp)
    {
        if (FindRule(comp) is { } existing)
            return existing;

        if (GameTicker.AddGameRule(id) is not { } rule)
            return null;

        RemComp<LoadMapRuleComponent>(rule);
        var antag = Comp<AntagSelectionComponent>(rule);
        antag.AssignmentHandled = true; // don't do normal selection.
        GameTicker.StartGameRule(rule.AsNullable());
        return (rule, antag);
    }

    protected override float GetWeight(ICommonSession player)
    {
        if (!_pref.TryGetCachedPreferences(player.UserId, out var prefs))
            return 1f;

        var highestWeight = 1f;

        foreach (var (jobId, priority) in prefs.SelectedCharacter.JobPriorities)
        {
            if (priority != JobPriority.High)
                continue;

            if (!Jobs.TryGetAllDepartments(jobId, out var depts))
                continue;

            foreach (var department in depts)
            {
                var departmentProto = ProtoMan.Index<DepartmentPrototype>(department);

                highestWeight = Math.Max(highestWeight, departmentProto.AntagWeight);
            }
        }

        return highestWeight;
    }
}
