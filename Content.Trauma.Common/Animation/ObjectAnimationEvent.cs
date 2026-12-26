namespace Content.Trauma.Common.Animation;

[ByRefEvent]
public record struct BeforeObjectAnimatedEvent(EntityUid Target, List<string> Components, EntityUid? Performer = null);

[ByRefEvent]
public record struct AfterObjectAnimatedEvent(EntityUid Target);
