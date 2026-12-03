// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;

namespace Content.Trauma.Shared.Heretic.Rituals;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class LimitedRitualComponent : Component
{
    /// <summary>
    /// How many entities ritual can create at once.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public int Limit;

    /// <summary>
    /// If ritual creates ghouls and <see cref="Limit"/> is greater than 0 and reached,
    /// this is value corresponds to the amount of times we kill existing inactive ghoul to free up the limit
    /// Basically set this to the amount of ghouls that is spawned by this ritual
    /// </summary>
    [DataField]
    public int LimitGhoulCleanupIterations = 1;

    /// <summary>
    /// All entities created by this ritual.
    /// Used for limit check.
    /// </summary>
    [DataField, AutoNetworkedField]
    public HashSet<EntityUid> LimitedOutput = new();

    /// <summary>
    /// Events that are raised if <see cref="Limit"/> has reached <see cref="LimitedOutput"/> count
    /// If this is empty, ritual gets canceled normally
    /// </summary>
    [DataField]
    public EntityEffect[]? LimitReachedEffects;
}
