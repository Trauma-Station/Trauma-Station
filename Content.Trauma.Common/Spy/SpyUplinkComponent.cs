// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;

namespace Content.Trauma.Common.Spy;

/// <summary>
/// Added to pda, all spies can view and claim bounties through it
/// Other people can view it too but only if <see cref ="AvailableRewards"/> is not empty
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class SpyUplinkComponent : Component
{
    public override bool SessionSpecific => true;

    /// <summary>
    /// Rewards that are available for collection
    /// Either SpyRewardPrototype or ListingPrototype
    /// </summary>
    [DataField, AutoNetworkedField]
    public List<string> AvailableRewards = new();

    /// <summary>
    /// Mind of whoever owns it, used for examine info
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? OwnerMind;

    /// <summary>
    /// Spy gamerule
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? Rule;

    [DataField]
    public SoundSpecifier StealStartSound = new SoundPathSpecifier("/Audio/_Trauma/Effects/pshoom.ogg");

    [DataField]
    public SoundSpecifier StealEndSound = new SoundPathSpecifier("/Audio/_Trauma/Effects/wewewew.ogg");
}
