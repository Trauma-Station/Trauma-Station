using Content.Server.GameTicking.Rules.Components;
using Content.Shared.Antag.Components;
using Robust.Shared.Prototypes;
using Content.Shared.Preferences;
using Robust.Shared.Player;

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

        foreach (var (jobId, priority) in prefs.SelectedCharacter.JobPriorities)
        {
            if (priority != JobPriority.High)
                continue;

            if (Jobs.JobIsInDepartment(jobId, "Security") || Jobs.JobIsInDepartment(jobId, "Command"))
            {
                return 1.25f;
            }
        }

        return 1f;
    }
}
