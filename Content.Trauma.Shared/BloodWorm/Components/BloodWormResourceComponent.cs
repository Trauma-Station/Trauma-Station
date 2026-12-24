// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Shared.Alert;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Trauma.Shared.BloodWorm.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BloodWormResourceComponent : Component
{
    [DataField, AutoNetworkedField]
    public int BloodAmount;

    [DataField]
    public ProtoId<AlertPrototype> BloodAlert = "BloodWormBlood";
}
