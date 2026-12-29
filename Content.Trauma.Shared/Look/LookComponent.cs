// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Look;

/// <summary>
/// Lets a mob shift its view towards the mouse cursor.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class LookComponent : Component
{
    // The furthest the mouse can reach, before dividing by Divisor
    private const float Reach = 0.8f;
    private const float DefaultDivisor = 0.1f;

    private float _divisor = DefaultDivisor;

    /// <summary>
    /// Lower values let the view move further.
    /// </summary>
    [DataField]
    public float Divisor
    {
        get => _divisor;
        set
        {
            _divisor = value;
            MaxOffsetSquared = MaxOffset * MaxOffset;
        }
    }

    public float MaxOffset => Reach / _divisor;

    public float MaxOffsetSquared { get; private set; } = Reach / DefaultDivisor * (Reach / DefaultDivisor);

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
