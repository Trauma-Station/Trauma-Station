// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Trauma.Server.BloodWorm.Objectives.Systems;

namespace Content.Trauma.Server.BloodWorm.Objectives.Components;

[RegisterComponent, Access(typeof(BloodWormTeamEscapeConditionSystem))]
public sealed partial class BloodWormTeamEscapeConditionComponent : Component
{
    [DataField]
    public int RequiredEscaped = 1;

    [DataField]
    public bool RequireHostedBody = false;

    [DataField]
    public bool RequireCommandHost = false;

    [DataField]
    public LocId Title = "objective-blood-worm-team-escape-title";

    [DataField]
    public LocId Description = "objective-blood-worm-team-escape-description";
}
