// SPDX-License-Identifier: AGPL-3.0-or-later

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
