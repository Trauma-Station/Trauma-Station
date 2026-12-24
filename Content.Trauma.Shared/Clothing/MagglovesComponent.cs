// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Alert;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Content.Shared.Clothing;

namespace Content.Trauma.Shared.Clothing;

[RegisterComponent, NetworkedComponent]
[Access(typeof(SharedMagglovesSystem))]
public sealed partial class MagglovesComponent : Component
{
    [DataField]
    public ProtoId<AlertPrototype> MagglovesAlert = "Maggloves";

    [DataField]
    public string? EnabledPrefix = "on";
}
