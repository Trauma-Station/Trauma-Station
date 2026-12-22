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
