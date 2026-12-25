// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.StatusIcon;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Trauma.Shared.BloodWorm.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class BloodWormInfectedComponent : Component
{
    [DataField("statusIcon")]
    public ProtoId<StatusIconPrototype> StatusIcon = "BloodWormInfectedFaction";
}
