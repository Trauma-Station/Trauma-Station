// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.ComplexEffects;

namespace Content.Trauma.Shared.Heretic.Rituals;

/// <summary>
/// Raised on ritual after heretic is set as ritual's owner
/// </summary>
[ByRefEvent]
public readonly record struct HereticRitualOwnerSetEvent(EntityUid Owner);

/// <summary>
/// Raised on ritual on invoke attempt for additional logic that can cancel it (like output limit)
/// </summary>
[ByRefEvent]
public record struct HereticRitualInvokeAttemptEvent(EntityUid User,
    Entity<ComplexEffectRaiserComponent, HereticRitualComponent> Ritual,
    bool Result = false,
    bool Handled = false,
    string? FailMessage = null);
