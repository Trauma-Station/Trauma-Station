// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Trauma.Common.Weapons;

[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class MeleeWeaponWindupComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? UserUid;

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

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan? WindupTimer;

    /// <summary>
    /// After windup ends, an attack will be made in this direction.
    /// Set when the user presses the attack button, so you have to aim in advance.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Vector2? WindupDirection;

    /// <summary>
    /// Whether we should do a light or a heavy attack at the end of the windup.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool WindupIsHeavy;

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
