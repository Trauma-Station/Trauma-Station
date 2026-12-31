// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Armor;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Storage;
using Content.Trauma.Common.Armor;
using Content.Trauma.Shared.Durability.Components;
using Content.Trauma.Shared.Durability.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;

namespace Content.Trauma.Shared.Armor;

public sealed partial class ArmorPlateSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private DeflectionSystem _deflection = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    [Dependency] private EntityQuery<ArmorPlateComponent> _query;
    [Dependency] private EntityQuery<ArmorPlateCarrierComponent> _carrierQuery;
    [Dependency] private EntityQuery<ArmorComponent> _armorQuery;
    [Dependency] private EntityQuery<ArmorDurabilityComponent> _armorDurabilityQuery;
    [Dependency] private EntityQuery<DurabilityComponent> _durabilityQuery;
    [Dependency] private EntityQuery<StorageComponent> _storageQuery;

    /// <summary>
    /// Gets the first unbroken plate in a carrier.
    /// </summary>
    public bool TryGetActivePlate(EntityUid carrier, out Entity<ArmorPlateComponent> plate)
    {
        plate = default;
        if (!_carrierQuery.HasComp(carrier) || !_storageQuery.TryComp(carrier, out var storage))
            return false;

        foreach (var uid in storage.Container.ContainedEntities)
        {
            if (!_query.TryComp(uid, out var comp) || IsBroken(uid))
                continue;

            plate = (uid, comp);
            return true;
        }

        return false;
    }

    private bool IsBroken(EntityUid plate)
    {
        return _armorDurabilityQuery.TryComp(plate, out var armor)
            && _durabilityQuery.TryComp(plate, out var durability)
            && durability.Damage.Float() >= armor.MaxHealth;
    }

    [SubscribeLocalEvent]
    private void OnModify(Entity<ArmorPlateCarrierComponent> ent, ref ArmorDurabilityModifyEvent args)
    {
        if (!TryGetActivePlate(ent, out var plate) || !_armorQuery.TryComp(plate, out var armor))
            return;

        var before = args.Damage.GetTotal();
        var modifiers = DamageSpecifier.PenetrateArmor(armor.Modifiers, args.Damage.ArmorPenetration);
        var ev = new ArmorDurabilityModifyEvent(args.Damage, modifiers, args.Multiplier);
        RaiseLocalEvent(plate, ref ev);
        if (!ev.Handled)
            return;

        var absorbed = (before - ev.Damage.GetTotal()).Float();

        // The carrier's own modifiers apply to whatever got through the plate
        args.Damage = DamageSpecifier.ApplyModifierSet(ev.Damage, args.Modifiers);
        args.Handled = true;

        // A deflected round deals no transferred damage
        var deflected = ev.Damage.GetTotal() <= 0 && _deflection.RollDeflect(plate);
        if (!deflected && absorbed > 0f && plate.Comp.DamageTransfer > 0f)
        {
            var type = plate.Comp.TransferType;
            args.Damage.DamageDict[type] = args.Damage.DamageDict.GetValueOrDefault(type)
                                           + FixedPoint2.New(absorbed * plate.Comp.DamageTransfer);
        }

        if (absorbed > 0f && plate.Comp.StaminaTransfer > 0f)
            _stamina.TakeStaminaDamage(Transform(ent).ParentUid, absorbed * plate.Comp.StaminaTransfer, visual: false);
    }

    [SubscribeLocalEvent]
    private void OnDurabilityChanged(Entity<ArmorPlateComponent> ent, ref DurabilityDamageChangedEvent args)
    {
        if (!_armorDurabilityQuery.TryComp(ent, out var armor)
            || args.OldDamage.Float() >= armor.MaxHealth
            || args.Damage.Float() < armor.MaxHealth)
            return;

        var carrier = Transform(ent).ParentUid;
        if (!_carrierQuery.HasComp(carrier))
            return;

        var wearer = Transform(carrier).ParentUid;

        if (_net.IsServer)
        {
            _audio.PlayPvs(new SoundCollectionSpecifier("MetalBreak"), wearer); // TODO: better sound
            var message = Loc.GetString("armor-plate-break", ("plate", Name(ent)));
            _popup.PopupEntity(message, wearer, wearer, PopupType.MediumCaution);
        }
    }

    [SubscribeLocalEvent]
    private void OnInserted(Entity<ArmorPlateCarrierComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        _movement.RefreshMovementSpeedModifiers(Transform(ent).ParentUid);
    }

    [SubscribeLocalEvent]
    private void OnRemoved(Entity<ArmorPlateCarrierComponent> ent, ref EntRemovedFromContainerMessage args)
    {
        _movement.RefreshMovementSpeedModifiers(Transform(ent).ParentUid);
    }

    [SubscribeLocalEvent]
    private void OnRefreshSpeed(Entity<ArmorPlateCarrierComponent> ent, ref InventoryRelayedEvent<RefreshMovementSpeedModifiersEvent> args)
    {
        if (!_storageQuery.TryComp(ent, out var storage))
            return;

        var penalty = 0f;
        foreach (var uid in storage.Container.ContainedEntities)
        {
            if (_query.TryComp(uid, out var plate))
                penalty += plate.SpeedPenalty;
        }

        var modifier = Math.Max(0f, 1f - penalty);
        args.Args.ModifySpeed(modifier, modifier);
    }

    [SubscribeLocalEvent]
    private void OnExamined(Entity<ArmorPlateCarrierComponent> ent, ref ExaminedEvent args)
    {
        if (TryGetActivePlate(ent, out var plate))
        {
            args.PushMarkup(Loc.GetString("armor-plate-carrier-active", ("plate", Name(plate))));

            if (_durabilityQuery.TryComp(plate, out var durability)
                && durability.ExamineTexts.TryGetValue(durability.DurabilityState, out var condition))
                args.PushMarkup(Loc.GetString(condition));
        }
        else
        {
            args.PushMarkup(Loc.GetString("armor-plate-carrier-empty"));
        }
    }
}
