// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Animation;

/// <summary>
/// Raised before an object is animated or possessed, to save its original components.
/// </summary>
[ByRefEvent]
public record struct BeforeObjectAnimatedEvent(EntityUid Target, List<string> Components, EntityUid Action, EntityUid? Performer = null);

/// <summary>
/// Raised after an object is animated or possessed.
/// </summary>
[ByRefEvent]
public record struct AfterObjectAnimatedEvent(EntityUid Target);
