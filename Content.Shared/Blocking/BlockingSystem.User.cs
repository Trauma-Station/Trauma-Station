// <Trauma>
using Content.Shared.Inventory;
using Content.Trauma.Common.Blocking;
using Content.Trauma.Common.Knowledge;
// </Trauma>
using Content.Shared.Blocking.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;

namespace Content.Shared.Blocking;

public sealed partial class BlockingSystem
{
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    [SubscribeLocalEvent]
    private void OnParentChanged(Entity<BlockingUserComponent> entity, ref EntParentChangedMessage args)
    {
        UserStopBlocking(entity);
    }

    [SubscribeLocalEvent]
    private void OnInsertAttempt(Entity<BlockingUserComponent> entity, ref ContainerGettingInsertedAttemptEvent args)
    {
        UserStopBlocking(entity);
    }

    [SubscribeLocalEvent]
    private void OnAnchorChanged(Entity<BlockingUserComponent> entity, ref AnchorStateChangedEvent args)
    {
        if (args.Anchored)
            return;

        UserStopBlocking(entity);
    }

    [SubscribeLocalEvent(before: [typeof(InventorySystem)])] // Trauma - Shield runs before worn armor
    private void OnUserDamageModified(Entity<BlockingUserComponent> entity, ref DamageModifyEvent args)
    {
        if (entity.Comp.BlockingItem is not { } item || !_blockQuery.TryComp(item, out var blocking))
            return;

        // <Trauma>
        if (args.Origin is not { } origin || args.Damage.HasFlag(DamageSpecifier.DamageFlags.NoParry))
            return;

        var attemptEv = new BlockAttemptEvent(entity);
        RaiseLocalEvent(item, ref attemptEv);
        if (attemptEv.Cancelled)
            return;
        // </Trauma>

        if (args.Damage.GetTotal() <= 0)
            return;

        var blockFraction = blocking.IsRaised ? blocking.ActiveBlockFraction : blocking.PassiveBlockFraction;
        // <Trauma>
        var fractionEv = new GetBlockFractionEvent(entity, item, blockFraction);
        RaiseLocalEvent(entity, ref fractionEv);
        blockFraction = fractionEv.Fraction;
        // </Trauma>
        blockFraction = Math.Clamp(blockFraction, 0, 1);

        // This is how much damage the shield is attempting to block
        var split = args.OriginalDamage * blockFraction;

        // <Trauma> - Flat AP and wear
        var modifierEv = new GetShieldModifierEvent(
            DamageSpecifier.PenetrateArmor(GetBlockingModifier((item, blocking)), args.Damage.ArmorPenetration),
            args.Damage, split);
        RaiseLocalEvent(item, ref modifierEv);

        // Shields with durability wear down instead of taking damage
        var damage = modifierEv.Handled ? split : _damageable.ChangeDamage(item, split);
        // </Trauma>
        // Of the damage that went through, reduce by the appropriate blocking modifiers.
        var blowthrough = DamageSpecifier.ApplyModifierSet(split, modifierEv.Modifiers); // Trauma - added modifierEv.Modifiers

        // <Trauma> - A deflecting shield stops the whole hit
        var deflectEv = new ShieldDeflectAttemptEvent(args.OriginalDamage, modifierEv.Modifiers);
        RaiseLocalEvent(item, ref deflectEv);

        args.Damage *= deflectEv.Deflected ? 0f : 1f - blockFraction;
        if (!deflectEv.Deflected)
            args.Damage += blowthrough;
        // </Trauma>

        if (blocking.IsRaised && damage.AnyPositive())
            _audio.PlayPredicted(blocking.BlockSound, entity, origin); // Trauma - PlayPvs -> PlayPredicted
    }

    [SubscribeLocalEvent]
    private void OnEntityTerminating(Entity<BlockingUserComponent> entity, ref EntityTerminatingEvent args)
    {
        if (!_blockQuery.TryComp(entity.Comp.BlockingItem, out var blockComponent))
            return;

        StopBlocking((entity.Comp.BlockingItem.Value, blockComponent), entity);
    }

    /// <summary>
    /// Check for the shield and has the user stop blocking
    /// Used where you'd like the user to stop blocking, but also don't want to remove the <see cref="BlockingUserComponent"/>
    /// </summary>
    /// <param name="entity">The user blocking</param>
    private void UserStopBlocking(Entity<BlockingUserComponent> entity)
    {
        if (!_blockQuery.TryComp(entity.Comp.BlockingItem, out var blockComponent))
            return;

        LowerShield((entity.Comp.BlockingItem.Value, blockComponent), entity);
    }
}
