// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Shared.Roles.Components;

namespace Content.Trauma.Shared.BloodWorm;

[RegisterComponent]
public sealed partial class BloodWormRoleComponent : BaseMindRoleComponent
{
    [DataField]
    public float LifetimeConsumedBlood;
}
