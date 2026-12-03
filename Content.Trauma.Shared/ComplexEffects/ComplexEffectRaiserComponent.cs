// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.ComplexEffects;

/// <summary>
/// Complex entity effects/conditions can communicate with each other using intermediate data passed from outside
/// or from other complex effects/conditions
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ComplexEffectRaiserComponent : Component
{
    /// <summary>
    /// Used for complex entity effects to store their results for other methods to use
    /// </summary>
    [DataField, NonSerialized]
    public Dictionary<string, object> Blackboard = new();

    public ComplexEffectRaiser Raiser = default!;
}
