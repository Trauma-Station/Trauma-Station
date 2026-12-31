// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Inventory;

namespace Content.Trauma.Shared.Hands;

/// <summary>
/// An event for checking the gloves if they can drop things
/// </summary>
[ByRefEvent]
public record struct NoDropCheckEvent(bool Cancelled = false) : IInventoryRelayEvent
{
    readonly SlotFlags IInventoryRelayEvent.TargetSlots => SlotFlags.GLOVES;
}
