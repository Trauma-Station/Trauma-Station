// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Trauma.Server.BloodWorm.Objectives.Systems;

namespace Content.Trauma.Server.BloodWorm.Objectives.Components;

[RegisterComponent, Access(typeof(BloodWormGrowthConditionSystem))]
public sealed partial class BloodWormGrowthConditionComponent : Component
{
    [DataField]
    public float TargetConsumedBlood;

    [DataField]
    public int MinTargetConsumedBlood = 6000;

    [DataField]
    public int MaxTargetConsumedBlood = 10000;
}
