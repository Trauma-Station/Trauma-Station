// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Alert;
using Content.Shared.Atmos.Components;
using Content.Shared.Clothing.EntitySystems;
using Content.Shared.Clothing;
using Content.Shared.Gravity;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Item.ItemToggle.Components;
using Robust.Shared.Containers;
using Content.Shared.Standing;
using Content.Trauma.Shared.Hands;

namespace Content.Trauma.Shared.Clothing;


/// <summary>
/// A system for enabling and disabling the effects of Maggloves.
/// </summary>
public sealed partial class SharedMagglovesSystem : EntitySystem
{
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private ClothingSystem _clothing = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    [Dependency] private SharedContainerSystem _container = default!;

    [SubscribeLocalEvent]
    private void OnToggled(Entity<MagglovesComponent> ent, ref ItemToggledEvent args)
    {
        if (_clothing.IsEquipped(ent.Owner)
            && _container.TryGetContainingContainer((ent.Owner, null, null), out var container))
        {
            UpdateMaggloveEffects(container.Owner, ent, args.Activated);
        }
    }

    [SubscribeLocalEvent]
    private void OnGotUnequipped(Entity<MagglovesComponent> ent, ref ClothingGotUnequippedEvent args)
    {
        UpdateMaggloveEffects(args.Wearer, ent, false);
    }

    [SubscribeLocalEvent]
    private void OnGotEquipped(Entity<MagglovesComponent> ent, ref ClothingGotEquippedEvent args)
    {
        UpdateMaggloveEffects(args.Wearer, ent, _toggle.IsActivated(ent.Owner));
    }

    public void UpdateMaggloveEffects(EntityUid user, Entity<MagglovesComponent> ent, bool state)
    {
        if (state)
        {
            EnsureComp<NoDropComponent>(user);
            _alerts.ShowAlert(user, ent.Comp.MagglovesAlert);
        }
        else
        {
            RemComp<NoDropComponent>(user);
            _alerts.ClearAlert(user, ent.Comp.MagglovesAlert);
        }
    }
}
