// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Telescope;

/// <summary>
/// Lets a mob shift its view towards the mouse cursor.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class TelescopeComponent : Component
{
    /// <summary>
    /// Lower values let the view move further.
    /// </summary>
    [DataField]
    public float Divisor = 0.1f;

    /// <summary>
    /// How much of the remaining distance the view moves each frame at 60 FPS.
    /// </summary>
    [DataField]
    public float LerpAmount = 0.1f;

    [ViewVariables, AutoNetworkedField]
    public Vector2 Offset;

    /// <summary>
    /// Viewcone width multiplier when looking as far as possible.
    /// </summary>
    [DataField]
    public float ViewAngleMultiplier = 0.5f;
}
