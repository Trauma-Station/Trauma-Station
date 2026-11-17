// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Whitelist;

namespace Content.Trauma.Shared.Heretic.Rituals;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, EntityCategory("HereticRituals")]
public sealed partial class HereticRitualComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? RitualOwner;

    /// <summary>
    /// Tracks the amount of times the ritual got successfully invoked, some effects depend on it
    /// </summary>
    [DataField, AutoNetworkedField]
    public int InvokeAmount;

    /// <summary>
    /// Events that get raised on the ritual entity
    /// </summary>
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;

    /// <summary>
    /// Should this ritual play success animation and increase <see cref="InvokeAmount"/> if <see cref="Events"/> succeeded
    /// </summary>
    [DataField]
    public bool SuccessEffects = true;

    /// <summary>
    /// Loc entry on ritual failure.
    /// May be overriden by ritual events
    /// </summary>
    [DataField]
    public LocId? CancelLoc;
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class RitualIngredient : IEquatable<RitualIngredient>
{
    [DataField]
    public int Amount = 1;

    [DataField(required: true)]
    public EntityWhitelist Whitelist = new();

    [DataField]
    public EntityWhitelist? Blacklist;

    [DataField(required: true)]
    public LocId Name { get; private set; }

    public bool Equals(RitualIngredient? other)
    {
        if (other is null)
            return false;

        return ReferenceEquals(this, other) || Name.Equals(other.Name);
    }

    public override bool Equals(object? obj)
    {
        return ReferenceEquals(this, obj) || obj is RitualIngredient other && Equals(other);
    }

    public override int GetHashCode()
    {
        // ReSharper disable once NonReadonlyMemberInGetHashCode
        return Name.GetHashCode();
    }
}
