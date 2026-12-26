// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Damage.Components;
using Content.Shared.DoAfter;
using Content.Shared.EntityEffects;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Materials;
using Content.Shared.Popups;
using Content.Shared.Random.Helpers;
using Content.Shared.Stacks;
using Content.Shared.Tools.Components;
using Content.Shared.Tools.Systems;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using Content.Trauma.Shared.Durability.Components;
using Content.Trauma.Shared.Durability.Events;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared.Durability;

public sealed partial class DurabilitySystem : EntitySystem
{
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private SharedToolSystem _tool = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;

    private static readonly Dictionary<DurabilityState, Color> AssociatedColors = new()
    {
        {DurabilityState.Reinforced, new Color(98, 217, 195)},
        {DurabilityState.Pristine, new Color(117, 217, 98)},
        {DurabilityState.Worn, new Color(217, 191, 98)},
        {DurabilityState.Damaged, new Color(217, 140, 98)},
        {DurabilityState.Broken, new Color(217, 98, 98)},
        {DurabilityState.Destroyed, Color.Red},
    };

    private const string ExamineTextColor = "durability-repair-colortext";
    private const string ToolQualityPrefix = "durability-tool-";
    private const string ExamineTextRepairReqs = "durability-repair-needed";
    private static readonly HashSet<MaterialPrototype> ExamineMats = [];

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<DurabilityComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<DurabilityComponent, AttemptMeleeEvent>(OnAttemptMelee);
        SubscribeLocalEvent<DurabilityComponent, MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<DurabilityComponent, GetMeleeDamageEvent>(OnGetMeleeDamage);
        SubscribeLocalEvent<DurabilityComponent, AttemptShootEvent>(OnAttemptShoot);
        SubscribeLocalEvent<DurabilityComponent, GunShotEvent>(OnGunShot);
        SubscribeLocalEvent<DurabilityComponent, GunRefreshModifiersEvent>(OnGunRefreshModifiers);
        SubscribeLocalEvent<DurabilityComponent, DurabilityDamageChangedEvent>(OnDurabilityDamageChanged);
        SubscribeLocalEvent<GunComponent, DurabilityStateChangedEvent>(OnStateChangeGun);
        SubscribeLocalEvent<DurabilityComponent, DurabilityStateChangedEvent>(OnDurabilityStateChanged);
        SubscribeLocalEvent<DurabilityComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<DurabilityComponent, RepairItemDoAfterEvent>(OnRepairItemDoAfter);
        SubscribeLocalEvent<DurabilityComponent, RepairToolDoAfterEvent>(OnRepairToolDoAfter);
        SubscribeLocalEvent<CustomDurabilityModifierComponent, DurabilityStateChangedByEvent>(OnStateChangedBy);
    }

    private void OnStateChangedBy(Entity<CustomDurabilityModifierComponent> ent, ref DurabilityStateChangedByEvent args)
    {
        if (!TryComp(args.Weapon, out DurabilityComponent? comp) ||
            !TryComp(args.Weapon, out MeleeWeaponComponent? melee) ||
            !ent.Comp.MaxDurabilityStateModifiers.TryGetValue(args.NewState, out var vec))
            return;

        var damage = melee.Damage.GetTotal().Float();

        if (damage == 0f)
            return;

        float newDamage;
        switch (vec)
        {
            case { X: > 0f, Y: > 1f }:
                newDamage = MathF.Min(damage + vec.X, damage * vec.Y);
                break;
            case { X: < 0f, Y: < 1f }:
                newDamage = MathF.Max(damage + vec.X, damage * vec.Y);
                break;
            default:
                return;
        }

        comp.CustomDurabilityModifiers[args.NewState] = newDamage / damage;
        DirtyField(args.Weapon, comp, nameof(DurabilityComponent.CustomDurabilityModifiers));
    }

    public bool DamageEntity(EntityUid uid, FixedPoint2 amount, DurabilityComponent? comp = null,
        EntityUid? attacker = null, HashSet<EntityUid>? targets = null, EntityUid? used = null)
    {
        if (!Resolve(uid, ref comp))
            return false;
        //Dealing negative damage should always succeed since well, that's a positive effect.
        if (Math.Sign(amount.Value) > 0 && !RollDamageChance(uid, comp))
            return false;

        // Check if anything may end up negating the damage. Negative damage heals, obviously.
        var beforeEv = new DurabilityChangeAttemptEvent(uid, amount);
        RaiseLocalEvent(uid, ref beforeEv);
        amount = beforeEv.Damage;
        var oldDamage = comp.Damage;
        comp.Damage += amount;
        if (comp.Damage < -comp.MaxRepairBonus)
            comp.Damage = -comp.MaxRepairBonus; // cap lower bound
        DirtyField(uid, comp, nameof(DurabilityComponent.Damage));

        var oldState = comp.DurabilityState;
        comp.DurabilityState = GetDurabilityState(comp);
        DirtyField(uid, comp, nameof(DurabilityComponent.DurabilityState));
        // Don't raise the event if it didn't actually change.
        if (comp.DurabilityState != oldState)
        {
            var stateEv = new DurabilityStateChangedEvent(oldState,
                comp.DurabilityState, uid, attacker, targets, used);
            RaiseLocalEvent(uid, ref stateEv);
        }

        if (used is { } item)
        {
            var stateUsedEv = new DurabilityStateChangedByEvent(oldState,
                comp.DurabilityState, uid, attacker, targets, used);
            RaiseLocalEvent(item, ref stateUsedEv);
        }

        var afterEv = new DurabilityDamageChangedEvent(uid, comp.Damage, oldDamage);
        RaiseLocalEvent(uid, ref afterEv);
        return oldDamage != comp.Damage;
    }

    private bool RollDamageChance(EntityUid uid, DurabilityComponent comp)
    {
        return SharedRandomExtensions.PredictedProb(_timing,
            Math.Clamp(comp.DamageProbability, 0, 1),
            GetNetEntity(uid));
    }

    private DurabilityState GetDurabilityState(DurabilityComponent comp)
    {
        foreach (var (threshold, durabilityState) in comp.DurabilityThresholds.Reverse())
        {
            // handle reinforced if not defined
            if (durabilityState is DurabilityState.Pristine &&
                !comp.DurabilityThresholds.ContainsValue(DurabilityState.Reinforced) && comp.Damage < 0)
                return DurabilityState.Reinforced;

            if (comp.Damage < threshold * comp.DurabilityScale)
                continue;

            return durabilityState;
        }

        return DurabilityState.Pristine;
    }

    private float GetDurabilityModifier(DurabilityComponent comp)
    {
        if (!comp.CustomDurabilityModifiers.TryGetValue(comp.DurabilityState, out var mod) &&
            !comp.DurabilityModifiers.TryGetValue(comp.DurabilityState, out mod))
            return comp.DurabilityState is DurabilityState.Destroyed ? 0 : 1;
        return mod;
    }

    // Hello welcome to the super turbo shitcode inc™ string builder function of doom and gloom.
    private List<string> GetRepairMaterialString(DurabilityComponent comp)
    {
        ExamineMats.Clear();
        foreach (var material in comp.RepairMaterials.Keys)
        {
            if (!ProtoMan.Resolve(material, out var proto))
                continue;
            ExamineMats.Add(proto);
        }

        if (comp.RepairTool is null && ExamineMats.Count == 0)
            // ReSharper disable once UseCollectionExpression | literally cant, client no likey
            return new List<string> {Loc.GetString("durability-repair-irreparable")};
        var start = (ExamineMats.Count == 1 && comp.RepairTool is null) || (ExamineMats.Count == 0 && comp.RepairTool is not null)
            ? "durability-repair-single"
            : "durability-repair-multiple";
        // ReSharper disable once UseCollectionExpression | shut the fuck up I CANNNTTTTTT
        List<string> entries = new(){start};

        if (comp.RepairTool is {} tool)
        {
            entries.Add(Loc.GetString(ExamineTextColor,
                ("data", Loc.GetString($"{ToolQualityPrefix}{tool.Id.ToLower()}"))));
        }

        entries.AddRange(ExamineMats.Select(material => Loc.GetString(ExamineTextColor, ("data", $"{Loc.GetString(material.Name)} {Loc.GetString(material.Unit)}"))));

        // only one entry was added, first entry is just the starting text
        if (entries.Count == 2)
        {
            var dashIdx = entries[1].IndexOf("- ", StringComparison.Ordinal); // mega poo-poo stinky shitcode but unless i want to spend 2 hours rewriting this whole function, it stays.
            // ReSharper disable once UseCollectionExpression | SHUT UUUUPPPPP
            entries = new List<string>
            {
                $"{Loc.GetString(ExamineTextRepairReqs, ("requirements", Loc.GetString(entries[0])))}{entries[1].Remove(dashIdx, 2)}",
            };
            return entries;
        }

        entries[0] = Loc.GetString(ExamineTextRepairReqs, ("requirements", Loc.GetString(entries[0])));
        return entries;
    }

    private void OnExamined(Entity<DurabilityComponent> ent, ref ExaminedEvent args)
    {
        using (args.PushGroup("durability"))
        {
            if (ent.Comp.ExamineTexts.TryGetValue(ent.Comp.DurabilityState, out var text))
            {
                args.PushMarkup(Loc.GetString(text));
            }
            else
            {
                args.PushMarkup(Loc.GetString("durability-examine-condition",
                    ("color", AssociatedColors[ent.Comp.DurabilityState].ToHex()),
                    ("state", ent.Comp.DurabilityState.ToString())));
            }

            // only show if it even has melee damage
            if (HasComp<MeleeWeaponComponent>(ent))
            {
                args.PushMarkup(Loc.GetString("durability-examine-weapon",
                    ("color", AssociatedColors[ent.Comp.DurabilityState].ToHex()),
                    ("mod", $"{GetDurabilityModifier(ent.Comp):0.00}")));
            }

            // only show if it even has gun values like this
            if (HasComp<GunComponent>(ent))
            {
                args.PushMarkup(Loc.GetString("durability-examine-gun",
                    ("color", AssociatedColors[ent.Comp.DurabilityState].ToHex()),
                    ("mod", $"{GetDurabilityModifier(ent.Comp):0.00}")));
            }

            var entries = GetRepairMaterialString(ent.Comp);
            foreach (var entry in entries)
            {
                args.PushMarkup(entry);
            }
        }
    }

    private void OnAttemptMelee(Entity<DurabilityComponent> ent, ref AttemptMeleeEvent args)
    {
        // Prohibit attacking with a destroyed weapon; it is in such a state of disrepair that it cannot be used.
        if (ent.Comp.DurabilityState is not DurabilityState.Destroyed)
            return;
        args.Cancelled = true;
        if (ent.Comp.DestroyedSwingAttemptPopup.HasValue)
            args.Message = Loc.GetString(ent.Comp.DestroyedSwingAttemptPopup, ("weapon", Name(ent.Owner)));
    }

    private void OnMeleeHit(Entity<DurabilityComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit)
            return;

        // Check if anything can even take damage here. You really shouldn't lose durability for misclicking a puddle or something.
        if (!args.HitEntities.Any(HasComp<DamageableComponent>))
            return;

        var random = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent.Owner));
        var damage = random.NextFloat(ent.Comp.MinDamageRoll.Float(), ent.Comp.MaxDamageRoll.Float());
        DamageEntity(ent.Owner, damage, ent.Comp, args.User, args.HitEntities.ToHashSet());
    }

    private void OnGetMeleeDamage(Entity<DurabilityComponent> ent, ref GetMeleeDamageEvent args)
    {
        args.Damage *= GetDurabilityModifier(ent.Comp);
    }

    private void OnAttemptShoot(Entity<DurabilityComponent> ent, ref AttemptShootEvent args)
    {
        if (ent.Comp.DurabilityState is not DurabilityState.Destroyed)
            return;
        args.Cancelled = true;
        if (ent.Comp.DestroyedSwingAttemptPopup.HasValue)
            args.Message = Loc.GetString(ent.Comp.DestroyedSwingAttemptPopup, ("weapon", Name(ent.Owner)));
    }

    private void OnGunShot(Entity<DurabilityComponent> ent, ref GunShotEvent args)
    {
        var random = SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent.Owner));
        var damage = random.NextFloat(ent.Comp.MinDamageRoll.Float(), ent.Comp.MaxDamageRoll.Float());
        DamageEntity(ent.Owner, damage, ent.Comp, args.User); // targets not applicable
    }

    private void OnGunRefreshModifiers(Entity<DurabilityComponent> ent, ref GunRefreshModifiersEvent args)
    {
        var mod = GetDurabilityModifier(ent.Comp);
        args.FireRate *= mod;
        args.BurstFireRate *= mod;
        args.MaxAngle /= mod;
        args.MinAngle /= mod;
        args.AngleDecay *= mod;
        args.AngleIncrease *= mod;
        args.BurstCooldown /= mod;
    }

    private void OnDurabilityDamageChanged(Entity<DurabilityComponent> ent, ref DurabilityDamageChangedEvent args)
    {
        var diff = args.Damage - args.OldDamage;

        switch (Math.Sign(diff.Value))
        {
            case < 0:
            {
                var locId = args.OldDamage <= 0 && args.Damage <= 0 ? "durability-reinforce-popup" : "durability-repair-popup";
                var amount = args.OldDamage - FixedPoint2.Max(args.Damage, -ent.Comp.MaxRepairBonus);
                _popup.PopupCoordinates(
                    Loc.GetString(locId, ("weapon", Name(ent.Owner)), ("amount", amount)),
                    Transform(ent.Owner).Coordinates);
                break;
            }
            case > 0:
            {
                if (!ent.Comp.DamagePopups.TryGetValue(ent.Comp.DurabilityState, out var pool))
                    return;
                var locId = _random.Pick(pool);
                _popup.PopupCoordinates(Loc.GetString(locId),
                    Transform(ent.Owner).Coordinates,
                    PopupType.SmallCaution);
                break;
            }
            case 0 when ent.Comp.Damage <= -ent.Comp.MaxRepairBonus:
            {
                _popup.PopupCoordinates(
                    Loc.GetString("durability-repair-max", ("weapon", Name(ent.Owner))),
                    Transform(ent.Owner).Coordinates);
                break;
            }
        }
    }

    private void OnDurabilityStateChanged(Entity<DurabilityComponent> ent, ref DurabilityStateChangedEvent args)
    {
        if (ent.Comp.CustomDurabilityModifiers.Count > 0 && args.NewState != args.OldState)
        {
            foreach (var state in ent.Comp.CustomDurabilityModifiers.Keys.ToList())
            {
                if (args.NewState < args.OldState)
                {
                    if (state > args.NewState)
                        ent.Comp.CustomDurabilityModifiers.Remove(state);
                }
                else
                {
                    if (state < args.NewState)
                        ent.Comp.CustomDurabilityModifiers.Remove(state);
                }
            }

            DirtyField(ent, ent.Comp, nameof(DurabilityComponent.CustomDurabilityModifiers));
        }

        if (args.NewState is not DurabilityState.Destroyed)
            return;

        if (ent.Comp.OnBreakEffects is { } effects)
            _effects.ApplyEffects(ent, effects, user: args.Attacker);
        if (!ent.Comp.DeleteOnDestroyed)
            return;
        QueueDel(ent.Owner);

        // TODO: remove this and make any weapon hit reset user's innate melee NextAttack
        if (TryComp<MeleeWeaponComponent>(args.Attacker, out var userMelee))
        {
            userMelee.NextAttack = _timing.CurTime + TimeSpan.FromSeconds(1 / userMelee.AttackRate);
            DirtyField(args.Attacker.Value, userMelee, nameof(MeleeWeaponComponent.NextAttack));
        }
    }

    private void OnStateChangeGun(Entity<GunComponent> ent, ref DurabilityStateChangedEvent args)
    {
        // guns need to refresh modifiers
        _gun.RefreshModifiers(ent.AsNullable(), args.Attacker);
    }

    private void OnInteractUsing(Entity<DurabilityComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Target != ent.Owner || args.Handled)
            return;

        // don't care if it's not damaged and can't be over-repaired any further
        if (ent.Comp.Damage <= -ent.Comp.MaxRepairBonus)
            return;

        if (TryComp<ToolComponent>(args.Used, out var tool) && ent.Comp.RepairTool is { } quality)
        {
            if (_tool.HasQuality(args.Used, ent.Comp.RepairTool, tool))
            {
                _tool.UseTool(args.Used,
                    args.User,
                    args.Target,
                    ent.Comp.RepairDoAfter,
                    [quality],
                    new RepairToolDoAfterEvent(),
                    out _,
                    ent.Comp.FuelCost,
                    tool);
                args.Handled = true;
                return;
            }
            // fall through to see if it is an accepted material
        }

        if (!HasComp<MaterialComponent>(args.Used))
            return;
        if (!TryComp<PhysicalCompositionComponent>(args.Used, out var composition))
            return;

        var minmax = ent.Comp.RepairMaterials
            .Where(kvp => composition.MaterialComposition.ContainsKey(kvp.Key))
            .Select(kvp => kvp.Value)
            .FirstOrNull();

        if (minmax is null)
            return;

        _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager,
            args.User,
            ent.Comp.RepairDoAfter,
            new RepairItemDoAfterEvent(minmax.Value),
            ent.Owner,
            args.Target,
            args.Used));
        args.Handled = true;
    }

    private void OnRepairItemDoAfter(Entity<DurabilityComponent> ent, ref RepairItemDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || Deleted(args.Used))
            return;

        var (min, max) = args.MinMax;

        // deal negative damage to heal
        if (!DamageEntity(ent.Owner,
                -SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent.Owner)).NextFloat(min, max),
                ent.Comp,
                used: args.Used))
            return;

        if (TryComp<StackComponent>(args.Used, out var stack))
            _stack.ReduceCount((args.Used.Value, stack), 1);
        else
            QueueDel(args.Used);

        args.Handled = true;
    }

    private void OnRepairToolDoAfter(Entity<DurabilityComponent> ent, ref RepairToolDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || Deleted(args.Used))
            return;

        if (ent.Comp.RepairTool is null)
            return;

        var (min, max) = ent.Comp.ToolRepairAmount;

        DamageEntity(ent.Owner,
            -SharedRandomExtensions.PredictedRandom(_timing, GetNetEntity(ent.Owner)).NextFloat(min, max),
            ent.Comp,
            used: args.Used);

        _tool.PlayToolSound(args.Used.Value, Comp<ToolComponent>(args.Used.Value), args.User);

        args.Handled = true;
    }

    public void SetScale(Entity<DurabilityComponent?> ent, FixedPoint2 scale)
    {
        if (!Resolve(ent, ref ent.Comp, false) || ent.Comp.DurabilityScale == scale)
            return;

        ent.Comp.DurabilityScale = scale;
        DirtyField(ent, ent.Comp, nameof(DurabilityComponent.DurabilityScale));
    }
}

[Serializable, NetSerializable]
public enum DurabilityState : sbyte
{
    Reinforced = -1,
    Pristine = 0,
    Worn = 1,
    Damaged = 2,
    Broken = 3,
    Destroyed = 4,
}
