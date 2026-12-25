// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Server.BloodWorm.Objectives.Systems;

namespace Content.Trauma.Server.BloodWorm.Objectives.Components;

[RegisterComponent, Access(typeof(BloodWormReproductionConditionSystem))]
public sealed partial class BloodWormReproductionConditionComponent : Component
{
    [DataField]
    public int RequiredWormCount = 3;
}
