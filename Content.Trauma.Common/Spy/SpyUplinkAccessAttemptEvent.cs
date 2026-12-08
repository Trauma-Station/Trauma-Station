// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Player;

namespace Content.Trauma.Common.Spy;

[ByRefEvent]
public record struct SpyUplinkAccessAttemptEvent(ICommonSession? Player, bool CanAccess = false);
