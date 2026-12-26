// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Animation;

/// <summary>
/// Put on an animate action to limit how many objects one caster can keep alive.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AnimationLimitComponent : Component
{
    [DataField]
    public int Max = 5;

    /// <summary>
    /// How many objects the owner of this action currently has animated.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Count;
}
