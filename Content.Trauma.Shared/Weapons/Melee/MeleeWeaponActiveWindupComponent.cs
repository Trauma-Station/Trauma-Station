// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Trauma.Shared.Weapons;

/// <summary>
/// Tracks windup time of melee weapons, and stores the required attack parameters.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class MeleeWeaponActiveWindupComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid UserUid;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan WindupTimer;

    /// <summary>
    /// After windup ends, an attack will be made in this direction.
    /// Set when the user presses the attack button, so you have to aim in advance.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Vector2 WindupDirection;

    /// <summary>
    /// Whether we should do a light or a heavy attack at the end of the windup.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool WindupIsHeavy;
}
