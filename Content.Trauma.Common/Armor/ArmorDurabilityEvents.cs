// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;

namespace Content.Trauma.Common.Armor;

/// <summary>
/// Raised on armor to let durability replace the normal modifier calculation.
/// </summary>
[ByRefEvent]
public record struct ArmorDurabilityModifyEvent(
    DamageSpecifier Damage,
    DamageModifierSet Modifiers,
    float Multiplier,
    bool Handled = false);

/// <summary>
/// Broadcast once all damage modifiers for one attack have run.
/// </summary>
[ByRefEvent]
public record struct AttackDamageModifiedEvent;

/// <summary>
/// Raised on armor to get how much of its protection is left.
/// </summary>
[ByRefEvent]
public record struct ArmorProtectionScaleEvent(float Scale = 1f)
{
    /// <summary>
    /// Weakens a resistance coefficient.
    /// </summary>
    public readonly float Apply(float coefficient) => coefficient < 1f ? 1f - (1f - coefficient) * Scale : coefficient;
}

/// <summary>
/// Raised on a body part hit by an explosion, to wear down the armor covering it.
/// </summary>
[ByRefEvent]
public record struct ArmorExplosionWearEvent(DamageSpecifier Damage);
