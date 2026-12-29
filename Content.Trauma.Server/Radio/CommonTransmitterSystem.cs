// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Inventory.Events;
using Content.Shared.Radio.Components;
using Content.Trauma.Shared.Radio;

namespace Content.Trauma.Server.Radio;

/// <summary>
/// Entity wearing radio with send privileges gets send privileges
/// </summary>

public sealed partial class CommonTransmitterSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnEquipped(Entity<CommonTransmitterComponent> ent, ref GotEquippedEvent args)
    {
        if (TryComp(ent, out HeadsetComponent? headset) && args.SlotFlags.HasFlag(headset.RequiredSlot))
            EnsureComp<CommonTransmitterComponent>(args.EquipTarget);
    }

    [SubscribeLocalEvent]
    private void OnUnequipped(Entity<CommonTransmitterComponent> ent, ref GotUnequippedEvent args)
    {
        if (TryComp(ent, out HeadsetComponent? headset) && args.SlotFlags.HasFlag(headset.RequiredSlot))
            RemCompDeferred<CommonTransmitterComponent>(args.EquipTarget);
    }
}
