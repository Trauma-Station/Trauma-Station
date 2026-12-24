// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;

namespace Content.Trauma.Common.Armor;

[ByRefEvent]
public record struct ThrownHitStartedEvent;

[ByRefEvent]
public record struct ThrownHitFinishedEvent(EntityUid Item, EntityUid Target, EntityUid? Thrower, DamageSpecifier Dealt);
