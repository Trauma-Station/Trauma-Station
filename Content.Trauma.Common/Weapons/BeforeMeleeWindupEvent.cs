// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Map;

namespace Content.Trauma.Common.Weapons;

[ByRefEvent]
public record struct BeforeMeleeWindupEvent(NetCoordinates Coordinates, EntityUid User, bool IsLeftClick, bool Cancel = false);
