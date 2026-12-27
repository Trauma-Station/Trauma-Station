// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.NPC;

/// <summary>
/// Removes the player's mind and wakes the NPC when they leave this entity.
/// </summary>
[RegisterComponent]
public sealed partial class ReturnToNpcComponent : Component
{
    /// <summary>
    /// Whether to do this when the player ghosts.
    /// </summary>
    [DataField]
    public bool OnGhost = true;

    /// <summary>
    /// Whether to do this when the player disconnects.
    /// </summary>
    [DataField]
    public bool OnDisconnect = true;
}
