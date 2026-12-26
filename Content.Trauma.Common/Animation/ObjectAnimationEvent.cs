// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Animation;

[ByRefEvent]
public record struct BeforeObjectAnimatedEvent(EntityUid Target, List<string> Components, EntityUid Action, EntityUid? Performer = null);

[ByRefEvent]
public record struct AfterObjectAnimatedEvent(EntityUid Target);
