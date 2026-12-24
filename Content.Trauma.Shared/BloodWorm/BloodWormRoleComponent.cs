// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Roles.Components;

namespace Content.Trauma.Shared.BloodWorm;

[RegisterComponent]
public sealed partial class BloodWormRoleComponent : BaseMindRoleComponent
{
    [DataField]
    public float LifetimeConsumedBlood;
}
