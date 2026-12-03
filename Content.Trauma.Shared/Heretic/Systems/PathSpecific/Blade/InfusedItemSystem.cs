// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage.Components;
using Content.Shared.EntityEffects;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.StatusEffect;
using Content.Shared.Throwing;
using Content.Shared.Weapons.Melee.Events;
using Content.Trauma.Shared.Heretic.Components.PathSpecific.Blade;
using System.Linq;

namespace Content.Trauma.Shared.Heretic.Systems.PathSpecific.Blade;

public sealed partial class InfusedItemSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;

    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedItemSystem _item = default!;
    [Dependency] private SharedMansusGraspSystem _grasp = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedEntityEffectsSystem _effects = default!;

    [SubscribeLocalEvent]
    private void OnInfusedExamine(Entity<MansusInfusedComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("mansus-infused-item-examine"));
    }

    [SubscribeLocalEvent]
    private void OnInfusedInteract(Entity<MansusInfusedComponent> ent, ref InteractHandEvent args)
    {
        var target = args.User;

        if (_heretic.IsHereticOrGhoul(target))
            return;

        _effects.TryApplyEffect(target, ent.Comp.InfusedTouchEffect);

        _hands.TryDrop(target, Transform(target).Coordinates);
        SpendInfusionCharges(ent);
    }

    [SubscribeLocalEvent]
    private void OnThrowHit(Entity<MansusInfusedComponent> ent, ref ThrowDoHitEvent args)
    {
        if (args.Component.Thrower is { } user && HasComp<DamageOtherOnHitComponent>(ent))
            ApplyInfusionEffects(ent, user, args.Target);
    }

    [SubscribeLocalEvent(after: new[] { typeof(HereticBladeSystem) })]
    private void OnInfusedMeleeHit(Entity<MansusInfusedComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.HitEntities.Count == 0 || args.Direction != null)
            return;

        ApplyInfusionEffects(ent, args.User, args.HitEntities.First());
    }

    private void ApplyInfusionEffects(Entity<MansusInfusedComponent> ent, EntityUid user, EntityUid target)
    {
        if (!_heretic.TryGetHereticComponent(user, out var heretic, out _) ||
            heretic.CurrentPath is not { } path)
            return;

        if (target == user)
            return;

        if (!HasComp<StatusEffectsComponent>(target) || !TryComp(target, out MobStateComponent? mobState) ||
            mobState.CurrentState == MobState.Dead)
            return;

        _effects.TryApplyEffect(target, ent.Comp.InfusedHitEffect, user: user);
        _grasp.ApplyMark(target, path, heretic.PassiveLevel);
        SpendInfusionCharges(ent);
    }

    private void SpendInfusionCharges(Entity<MansusInfusedComponent> ent)
    {
        if (_net.IsClient)
            return;

        ent.Comp.AvailableCharges -= 1;
        if (ent.Comp.AvailableCharges <= 0)
            RemComp(ent.Owner, ent.Comp);
    }

    [SubscribeLocalEvent]
    private void OnInfusedStartup(Entity<MansusInfusedComponent> ent, ref ComponentStartup args)
    {
        _appearance.SetData(ent, InfusedBladeVisuals.Infused, true);
        _item.SetHeldPrefix(ent, ent.Comp.HeldPrefix);
    }

    [SubscribeLocalEvent]
    private void OnInfusedShutdown(Entity<MansusInfusedComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _appearance.SetData(ent, InfusedBladeVisuals.Infused, false);
        _item.SetHeldPrefix(ent, null);
    }
}
