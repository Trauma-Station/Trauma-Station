// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Medical.Shared.Body;
using Content.Shared.Armor;
using Content.Shared.Blocking.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Trauma.Common.Armor;
using Content.Trauma.Common.Blocking;
using Content.Trauma.Shared.Durability;
using Content.Trauma.Shared.Durability.Components;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared.Armor;

public sealed partial class ArmorDurabilitySystem : EntitySystem
{
    [Dependency] private DurabilitySystem _durability = default!;
    [Dependency] private ArmorPlateSystem _plates = default!;
    [Dependency] private IGameTiming _timing = default!;

    [Dependency] private EntityQuery<BlockingComponent> _blockingQuery;
    [Dependency] private EntityQuery<ArmorDurabilityComponent> _query;
    [Dependency] private EntityQuery<ArmorComponent> _armorQuery;
    [Dependency] private EntityQuery<DurabilityComponent> _durabilityQuery;

    /// <summary>
    /// Wear collected from the current attack, which can hit several body parts.
    /// </summary>
    private readonly Dictionary<EntityUid, float> _pending = new();

    /// <summary>
    /// How many multi-part attacks are currently being applied.
    /// Example: Explosion
    /// </summary>
    private int _attackDepth;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Fallback in case an attack never finished
        _attackDepth = 0;
        ApplyPendingWear();
    }

    [SubscribeLocalEvent]
    private void OnModify(Entity<ArmorDurabilityComponent> ent, ref ArmorDurabilityModifyEvent args)
    {
        if (!_armorQuery.TryComp(ent, out var armor))
            return;

        var scale = GetProtectionScale(ent) * args.Multiplier;

        var ignoresAp = (armor.Modifiers.IgnoreArmorPierceFlags & (int) PartialArmorPierceFlags.Positive) != 0;
        var penetration = ignoresAp ? 0f : args.Damage.FlatArmorPenetration;

        var modifiers = new DamageModifierSet();
        foreach (var (type, flat) in args.Modifiers.FlatReductions)
        {
            // Negative values are vulnerabilities, leave them alone
            modifiers.FlatReductions[type] = flat > 0f ? Math.Max(0f, flat - penetration) * scale : flat;
        }

        foreach (var (type, coefficient) in args.Modifiers.Coefficients)
        {
            var strength = coefficient < 1f ? scale : args.Multiplier;
            modifiers.Coefficients[type] = 1f - (1f - coefficient) * strength;
        }

        AddWear(ent, args.Damage);

        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage, modifiers);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnGetScale(Entity<ArmorDurabilityComponent> ent, ref ArmorProtectionScaleEvent args)
    {
        args.Scale *= GetProtectionScale(ent);
    }

    private float GetProtectionScale(Entity<ArmorDurabilityComponent> ent)
    {
        if (!_durabilityQuery.TryComp(ent, out var durability))
            return 1f;

        var health = Math.Clamp(1f - durability.Damage.Float() / ent.Comp.MaxHealth, 0f, 1f);
        return MathF.Pow(Math.Min(1f, health / ent.Comp.FullProtectionThreshold), ent.Comp.FalloffExponent);
    }

    [SubscribeLocalEvent]
    private void OnAttackModified(ref AttackDamageModifiedEvent args)
    {
        ApplyPendingWear();
    }

    [SubscribeLocalEvent]
    private void OnAttackStarted(ref AttackDamageStartedEvent args)
    {
        _attackDepth++;
    }

    [SubscribeLocalEvent]
    private void OnAttackFinished(ref AttackDamageFinishedEvent args)
    {
        _attackDepth--;
        ApplyPendingWear();
    }

    private void ApplyPendingWear()
    {
        if (_attackDepth > 0)
            return;

        foreach (var (uid, wear) in _pending)
        {
            if (_query.TryComp(uid, out var comp))
                _durability.DamageEntity(uid, Math.Min(wear, comp.MaxDamagePerHit));
        }

        _pending.Clear();
    }

    [SubscribeLocalEvent]
    private void OnExplosionWear(Entity<CoveredPartComponent> ent, ref ArmorExplosionWearEvent args)
    {
        foreach (var armor in ent.Comp.Covered)
        {
            var target = _plates.TryGetActivePlate(armor, out var plate) ? plate.Owner : armor;
            if (_query.TryComp(target, out var comp))
                AddWear((target, comp), args.Damage);
        }
    }

    private void AddWear(Entity<ArmorDurabilityComponent> ent, DamageSpecifier damage)
    {
        var wear = 0f;
        foreach (var (type, value) in damage.DamageDict)
        {
            if (value > 0)
                wear += value.Float() * ent.Comp.WearModifiers.GetValueOrDefault(type);
        }

        if (wear > 0f)
            _pending[ent] = _pending.GetValueOrDefault(ent) + wear;
    }

    [SubscribeLocalEvent]
    private void OnShieldModify(Entity<ArmorDurabilityComponent> ent, ref GetShieldModifierEvent args)
    {
        var scale = GetProtectionScale(ent);
        var penetration = args.Damage.FlatArmorPenetration;

        // Make a new set, the original belongs to the shield
        var modifiers = new DamageModifierSet();
        foreach (var (type, flat) in args.Modifiers.FlatReductions)
        {
            modifiers.FlatReductions[type] = flat > 0f ? Math.Max(0f, flat - penetration) * scale : flat;
        }

        foreach (var (type, coefficient) in args.Modifiers.Coefficients)
        {
            modifiers.Coefficients[type] = coefficient < 1f ? 1f - (1f - coefficient) * scale : coefficient;
        }

        AddWear(ent, args.Split);
        args.Modifiers = modifiers;
        args.Handled = true;
    }

    /// <summary>
    /// Direct damage to a shield wears it down too.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnShieldDamaged(Entity<ArmorDurabilityComponent> ent, ref DamageChangedEvent args)
    {
        if (_timing.ApplyingState
            || !args.DamageIncreased
            || args.DamageDelta is not { } delta
            || !_blockingQuery.HasComp(ent))
            return;

        AddWear(ent, delta);
        ApplyPendingWear();
    }
}
