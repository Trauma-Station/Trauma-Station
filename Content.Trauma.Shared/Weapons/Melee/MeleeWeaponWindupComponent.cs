// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;

namespace Content.Trauma.Shared.Weapons;

/// <summary>
/// Applies a set delay to melee weapon wideswings. Ignores precise attacks (it would be impossible to aim).
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class MeleeWeaponWindupComponent : Component
{
    /// <summary>
    /// The delay this weapon will have before making a light attack.
    /// Does NOT apply to precise (sprite click) attacks, so you may want to set CanPreciseAttack to false.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan LightWindup;

    /// <summary>
    /// The delay this weapon will have before making a heavy attack.
    /// </summary>
    [DataField, AutoNetworkedField]
    public TimeSpan HeavyWindup;

    /// <summary>
    /// The sound which plays at the start of a windup for a light attack.
    /// </summary>
    [DataField]
    public SoundSpecifier? LightWindupSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    /// <summary>
    /// The sound which plays at the start of a windup for a heavy attack.
    /// </summary>
    [DataField]
    public SoundSpecifier? HeavyWindupSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");

    /// <summary>
    /// The visual effect which plays at the start of a windup for a heavy attack.
    /// </summary>
    [DataField]
    public EntProtoId? WindupVfx = "WindupEffectFlash";
}
