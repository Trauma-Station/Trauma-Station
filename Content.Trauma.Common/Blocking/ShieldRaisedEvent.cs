// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Blocking;

[ByRefEvent]
public record struct ShieldRaisedEvent(EntityUid User, bool Raised);
