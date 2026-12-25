// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Clothing;
using Content.Shared.Gravity;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle;
using Content.Trauma.Common.Throwing;

namespace Content.Trauma.Shared.Clothing;

public sealed partial class MagbootsKnockbackSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    [Dependency] private SharedGravitySystem _gravity = default!;

    [SubscribeLocalEvent]
    private void OnThrownAttempt(Entity<InventoryComponent> ent, ref BeingThrownAttemptEvent args)
    {
        _inventory.RelayEvent(ent, ref args);
    }

    [SubscribeLocalEvent]
    private void OnBootsThrownAttempt(Entity<MagbootsComponent> ent, ref InventoryRelayedEvent<BeingThrownAttemptEvent> args)
    {
        args.Args.Cancelled |= IsGripping(ent);
    }

    private bool IsGripping(Entity<MagbootsComponent> ent)
    {
        return _toggle.IsActivated(ent.Owner)
               && (!ent.Comp.RequiresGrid || _gravity.EntityOnGravitySupportingGridOrMap(ent.Owner));
    }
}
