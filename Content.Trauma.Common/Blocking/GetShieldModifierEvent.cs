// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;

namespace Content.Trauma.Common.Blocking;

/// <summary>
/// Raised on a shield to adjust its modifiers for a hit and wear it down.
/// </summary>
[ByRefEvent]
public record struct GetShieldModifierEvent(
    DamageModifierSet Modifiers,
    DamageSpecifier Damage,
    DamageSpecifier Split,
    bool Handled = false);

/// <summary>
/// Raised on a shield to see if it deflects the whole hit.
/// </summary>
[ByRefEvent]
public record struct ShieldDeflectAttemptEvent(
    DamageSpecifier Damage,
    DamageModifierSet Modifiers,
    bool Deflected = false);
