using Robust.Shared.Map;

namespace Content.Trauma.Common.Weapons;

[ByRefEvent]
public record struct BeforeMeleeWindupEvent(NetCoordinates Coordinates, EntityUid User, bool IsLeftClick, bool Cancel = false);
