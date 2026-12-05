// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Content.Shared.Whitelist;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared.Weapons.Melee;

public sealed partial class MeleeWeaponComponent
{
    /// <summary>
    /// If false, attacks by this weapon cannot be parried
    /// </summary>
    [DataField]
    public bool CanBeParried = true;

    /// <summary>
    /// Whitelist for the entities that can be hit on click attacks
    /// </summary>
    [DataField]
    public EntityWhitelist? ClickAttackWhitelist;

    /// <summary>
    /// If <see cref="AltClickAttack"/> is true, this acts as whitelist for entities that can be hit on click alt
    /// attacks
    /// </summary>
    [DataField]
    public EntityWhitelist? AltClickAttackWhitelist;

    /// <summary>
    /// If false, melee weapon won't miss on click attacks
    /// </summary>
    [DataField]
    public bool CanMiss = true;

    [DataField, AutoNetworkedField]
    public EntProtoId MissAnimation = "WeaponArcPunch";

    [DataField, AutoNetworkedField]
    public bool FlipAnimation = true;

    [DataField, AutoNetworkedField]
    public EntProtoId DisarmAnimation = "WeaponArcDisarm";

    /// <summary>
    /// Rotation of the animation.
    /// 0 degrees means the top faces the attacker.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Angle AnimationRotation = Angle.Zero;

    /// <summary>
    /// Shitmed Change: Part damage is multiplied by this amount for single-target attacks
    /// </summary>
    [DataField, AutoNetworkedField]
    public float ClickPartDamageMultiplier = 1f;

    /// <summary>
    /// Shitmed Change: Part damage is multiplied by this amount for heavy swings
    /// </summary>
    [DataField, AutoNetworkedField]
    public float HeavyPartDamageMultiplier = 1f;

    /// <summary>
    /// If false, the weapon will not do anything on right click. This also disables disarm attacks!
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool CanHeavyAttack = true;

    /// <summary>
    /// If true, any light attack that misses the target will become a wideswing instead.
    /// </summary>
    [DataField]
    public bool LightAttackWideswing;

    /// <summary>
    /// Weapon animation for light attack wideswings.
    /// </summary>
    [DataField]
    public EntProtoId LightWideswingAnimation = "WeaponArcSlash";

    /// <summary>
    /// Rotation of the animation for light attacks.
    /// </summary>
    [DataField]
    public Angle LightAnimationRotation = Angle.Zero;

    /// <summary>
    /// Damage that is dealt by a heavy attack. If null, will use base damage instead.
    /// </summary>
    [DataField, AutoNetworkedField]
    public DamageSpecifier? HeavyDamage;

    /// <summary>
    /// Range override for heavy attacks.
    /// </summary>
    [DataField]
    public float? HeavyRange;

    [DataField]
    public Angle? HeavyAngle;

    [DataField]
    public SoundSpecifier? HeavyHitSound;

    /// <summary>
    /// The delay this weapon will have before making a heavy attack.
    /// </summary>
    [DataField]
    public TimeSpan? Windup;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoNetworkedField]
    [AutoPausedField]
    public TimeSpan? WindupTimer;

    /// <summary>
    /// After windup ends, an attack will be made in this direction.
    /// Set when the user presses the attack button, so you have to aim in advance.
    /// </summary>
    [DataField, AutoNetworkedField]
    public Angle? WindupDirection;

    [DataField]
    public SoundSpecifier WindupSound = new SoundPathSpecifier("/Audio/Effects/thudswoosh.ogg");
}
