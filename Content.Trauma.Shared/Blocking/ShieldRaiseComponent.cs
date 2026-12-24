// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Blocking;

/// <summary>
/// Costs of holding a shield raised.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ShieldRaiseComponent : Component
{
    [DataField]
    public float SpeedModifier = 0.6f;

    [DataField]
    public float StaminaPerSecond = 2f;
}

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class ActiveShieldRaiseComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid User;

    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan NextDrain;
}
