using Content.Shared.Armor;
using Content.Shared.Damage;
using Content.Trauma.Common.Armor;
using Content.Trauma.Shared.Durability;
using Content.Trauma.Shared.Durability.Components;

namespace Content.Trauma.Shared.Armor;

public sealed partial class ArmorDurabilitySystem : EntitySystem
{
    [Dependency] private DurabilitySystem _durability = default!;

    /// <summary>
    /// Wear collected from the current attack, which can hit several body parts.
    /// </summary>
    private readonly Dictionary<EntityUid, float> _pending = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // fallback for damage dealt straight to a body part
        ApplyPendingWear();
    }

    [SubscribeLocalEvent]
    private void OnModify(Entity<ArmorDurabilityComponent> ent, ref ArmorDurabilityModifyEvent args)
    {
        if (!TryComp<DurabilityComponent>(ent, out var durability) || !TryComp<ArmorComponent>(ent, out var armor))
            return;

        var health = Math.Clamp(1f - durability.Damage.Float() / ent.Comp.MaxHealth, 0f, 1f);
        var scale = Math.Min(1f, health / ent.Comp.FullProtectionThreshold) * args.Multiplier;

        var ignoresAp = (armor.Modifiers.IgnoreArmorPierceFlags & (int) PartialArmorPierceFlags.Positive) != 0;
        var penetration = ignoresAp ? 0f : args.Damage.FlatArmorPenetration;

        var modifiers = new DamageModifierSet();
        foreach (var (type, flat) in args.Modifiers.FlatReductions)
        {
            // negative values are vulnerabilities, leave them alone
            modifiers.FlatReductions[type] = flat > 0f ? Math.Max(0f, flat - penetration) * scale : flat;
        }

        foreach (var (type, coefficient) in args.Modifiers.Coefficients)
        {
            var strength = coefficient < 1f ? scale : args.Multiplier;
            modifiers.Coefficients[type] = 1f - (1f - coefficient) * strength;
        }

        var wear = 0f;
        foreach (var (type, value) in args.Damage.DamageDict)
        {
            if (value > 0)
                wear += value.Float() * ent.Comp.WearModifiers.GetValueOrDefault(type);
        }

        if (wear > 0f)
            _pending[ent] = _pending.GetValueOrDefault(ent) + wear;

        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage, modifiers);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnAttackModified(ref AttackDamageModifiedEvent args)
    {
        ApplyPendingWear();
    }

    private void ApplyPendingWear()
    {
        foreach (var (uid, wear) in _pending)
        {
            if (TryComp<ArmorDurabilityComponent>(uid, out var comp))
                _durability.DamageEntity(uid, Math.Min(wear, comp.MaxDamagePerHit));
        }

        _pending.Clear();
    }
}
