namespace Content.Trauma.Common.Blocking;

[ByRefEvent]
public record struct ShieldRaisedEvent(EntityUid User, bool Raised);
