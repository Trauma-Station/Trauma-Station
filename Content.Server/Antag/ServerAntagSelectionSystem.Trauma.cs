using Content.Server.GameTicking.Rules.Components;
using Content.Shared.Antag.Components;
using Content.Shared.Preferences;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using System.Linq;

namespace Content.Server.Antag;

public sealed partial class ServerAntagSelectionSystem
{
    [Dependency] private EntityQuery<AntagSelectionComponent> _query = default!;

    [DataField] public List<string> PreferredDepartments = ["Security", "Command"];

    [DataField] public float PreferredDepartmentAntagWeight = 1.25f;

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

        foreach (var (jobId, priority) in prefs.SelectedCharacter.JobPriorities)
        {
            if (priority != JobPriority.High)
                continue;

            if (PreferredDepartments.Any(department => Jobs.JobIsInDepartment(jobId, department)))
            {
                return PreferredDepartmentAntagWeight;
            }
        }

        return 1f;
    }
}
