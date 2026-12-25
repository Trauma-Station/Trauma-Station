// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Inventory;
using Content.Trauma.Shared.Hands;
using Robust.Shared.GameStates;
using Content.Shared.Inventory.Events;

namespace Content.Trauma.Shared.Clothing;

[RegisterComponent, NetworkedComponent]
public sealed partial class NoDropComponent : Component;

public sealed class NoDropSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<NoDropComponent, InventoryRelayedEvent<NoDropCheckEvent>>(OnCanDrop);
    }

    private void OnCanDrop(Entity<NoDropComponent> ent, ref InventoryRelayedEvent<NoDropCheckEvent> args)
    {
        args.Args.Cancelled = true;
    }
}
