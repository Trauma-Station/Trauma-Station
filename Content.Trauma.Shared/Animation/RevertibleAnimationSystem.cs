// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Shared.Wraith.Components;
using Content.Shared.Actions.Components;
using Content.Shared.Actions.Events;
using Content.Shared.Bible.Components;
using Content.Shared.Chemistry;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee;
using Content.Trauma.Common.Animation;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Serialization.Manager;

namespace Content.Trauma.Shared.Animation;

/// <summary>
/// Turns animated and possessed objects back into what they were.
/// </summary>
public sealed partial class RevertibleAnimationSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private ISerializationManager _serialization = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedMindSystem _mind = default!;

    [Dependency] private EntityQuery<WraithPossessedComponent> _possessedQuery;
    [Dependency] private EntityQuery<DamageableComponent> _damageableQuery;
    [Dependency] private EntityQuery<ActionComponent> _actionQuery;

    private readonly List<Entity<RevertibleAnimationComponent>> _finished = new();

    // Changed by animating even though the action doesn't always list them
    private static readonly string[] Always = { "Damageable", "Destructible", "MeleeWeapon", "Reactive", "CollisionWake" };

    // Added indirectly while alive. Only removed if the object didn't have them.
    private static readonly string[] Indirect = { "ActiveInputMover", "Actions", "ActionsContainer", "ContainerContainer" };

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var query = EntityQueryEnumerator<RevertibleAnimationComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_actionQuery.HasComp(uid))
                continue;

            var possessed = _possessedQuery.HasComp(uid);
            comp.Possessed |= possessed;

            var dead = comp.Banished || GetDamage(uid) - comp.StartingDamage >= comp.RevertDamage;
            if (dead && possessed)
                RemCompDeferred<WraithPossessedComponent>(uid); // Returns the mind, revert next tick
            else if (dead || comp.Possessed && !possessed)
                _finished.Add((uid, comp));
        }

        foreach (var ent in _finished)
        {
            Revert(ent);
        }

        _finished.Clear();
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<RevertibleAnimationComponent> ent, ref ComponentShutdown args)
    {
        if (_net.IsServer && ent.Comp.Caster is { } caster)
            RefreshLimits(caster, ent);
    }

    private void RefreshLimits(EntityUid caster, EntityUid? ignored = null)
    {
        var count = 0;
        var objects = AllEntityQuery<RevertibleAnimationComponent>();
        while (objects.MoveNext(out var uid, out var comp))
        {
            if (uid != ignored && comp.Caster == caster)
                count++;
        }

        var limits = AllEntityQuery<AnimationLimitComponent, ActionComponent>();
        while (limits.MoveNext(out var uid, out var limit, out var action))
        {
            if (action.AttachedEntity is not { } performer
                || GetCaster(performer) != caster
                || limit.Count == count)
                continue;

            limit.Count = count;
            Dirty(uid, limit);
        }
    }

    [SubscribeLocalEvent]
    private void OnActionAttempt(Entity<AnimationLimitComponent> ent, ref ActionAttemptEvent args)
    {
        if (args.Cancelled || ent.Comp.Count < ent.Comp.Max)
            return;

        args.Cancelled = true;
        var message = Loc.GetString("revertible-animation-limit", ("max", ent.Comp.Max));
        _popup.PopupClient(message, args.User, args.User);
    }

    private EntityUid GetCaster(EntityUid performer)
        => _mind.TryGetMind(performer, out var mind, out _) ? mind : performer;

    [SubscribeLocalEvent]
    private void OnBeforeAnimated(ref BeforeObjectAnimatedEvent args)
    {
        if (_net.IsClient)
            return;

        var uid = args.Target;
        var first = !TryComp<RevertibleAnimationComponent>(uid, out var comp);
        TryComp<RevertibleAnimationComponent>(args.Action, out var settings);

        if (first && settings == null)
            return;

        comp ??= AddComp<RevertibleAnimationComponent>(uid);

        foreach (var name in args.Components.Concat(Always))
        {
            if (comp.Original.ContainsKey(name) || !Factory.TryGetRegistration(name, out var registration))
                continue;

            comp.Original[name] = TryComp(uid, registration.Type, out var original)
                ? Copy(name, original)
                : null;
        }

        foreach (var name in Indirect)
        {
            if (Factory.TryGetRegistration(name, out var registration) && !HasComp(uid, registration.Type))
                comp.Original.TryAdd(name, null);
        }

        if (!first || settings == null)
            return;

        comp.RevertDamage = settings.RevertDamage;
        comp.BanishReagent = settings.BanishReagent;
        comp.BanishAmount = settings.BanishAmount;

        if (args.Performer is { } performer)
        {
            var caster = GetCaster(performer);
            comp.Caster = caster;
            RefreshLimits(caster);
        }

        comp.StartingDamage = GetDamage(uid);
        comp.Anchored = Transform(uid).Anchored;

        if (TryComp<PhysicsComponent>(uid, out var physics))
        {
            comp.CanCollide = physics.CanCollide;
            comp.FixedRotation = physics.FixedRotation;
            comp.BodyType = physics.BodyType;
            comp.BodyStatus = physics.BodyStatus;
        }

        if (TryComp<FixturesComponent>(uid, out var fixtures))
        {
            foreach (var (id, fixture) in fixtures.Fixtures)
                comp.Fixtures[id] = (fixture.CollisionMask, fixture.CollisionLayer, fixture.Hard);
        }
    }

    [SubscribeLocalEvent]
    private void OnAfterAnimated(ref AfterObjectAnimatedEvent args)
    {
        if (_net.IsClient || !TryComp<RevertibleAnimationComponent>(args.Target, out var comp))
            return;

        // It turns back instead of breaking
        if (Factory.TryGetRegistration("Destructible", out var destructible))
            RemComp(args.Target, destructible.Type);

        // Keep the damage the item already did
        if (comp.Original.GetValueOrDefault("MeleeWeapon") is MeleeWeaponComponent original
            && TryComp<MeleeWeaponComponent>(args.Target, out var melee))
        {
            melee.Damage = new(original.Damage);
            Dirty(args.Target, melee);
        }

        if (Factory.TryGetRegistration("Reactive", out var reactive) && !HasComp(args.Target, reactive.Type))
            AddComp(args.Target, (Component) Factory.GetComponent("Reactive"));

        // Items stop colliding when they fall asleep, we want collision so spraying holy water works
        if (Factory.TryGetRegistration("CollisionWake", out var wake))
            RemComp(args.Target, wake.Type);

        if (TryComp<PhysicsComponent>(args.Target, out var physics))
            _physics.SetCanCollide(args.Target, true, body: physics);
    }

    [SubscribeLocalEvent]
    private void OnBibleUsed(Entity<BibleComponent> ent, ref BeforeRangedInteractEvent args)
    {
        if (args.Handled
            || !args.CanReach
            || args.Target is not { } target
            || !HasComp<BibleUserComponent>(args.User)
            || !TryComp<RevertibleAnimationComponent>(target, out var comp))
            return;

        args.Handled = true;
        Banish((target, comp), args.User);
    }

    [SubscribeLocalEvent]
    private void OnReaction(Entity<RevertibleAnimationComponent> ent, ref ReactionEntityEvent args)
    {
        if (args.Method == ReactionMethod.Touch
            && args.Reagent.ID == ent.Comp.BanishReagent
            && args.ReagentQuantity.Quantity >= ent.Comp.BanishAmount)
            Banish(ent);
    }

    private void Banish(Entity<RevertibleAnimationComponent> ent, EntityUid? user = null)
    {
        ent.Comp.Banished = true;
        var message = Loc.GetString("revertible-animation-banished", ("object", ent.Owner));
        if (user == null)
            _popup.PopupEntity(message, ent, PopupType.Medium); // Splashes have no user to predict for
        else
            _popup.PopupPredicted(message, ent, user, PopupType.Medium);
    }

    private void Revert(Entity<RevertibleAnimationComponent> ent)
    {
        var (uid, comp) = ent;

        if (_mind.TryGetMind(uid, out var mindId, out var mind))
            _mind.TransferTo(mindId, null, mind: mind);

        if (comp.Original.TryGetValue("Hands", out var originalHands)
            && originalHands == null
            && TryComp<HandsComponent>(uid, out var hands))
        {
            foreach (var held in _hands.EnumerateHeld((uid, hands)).ToList())
                _hands.TryDrop((uid, hands), held, checkActionBlocker: false);
        }

        foreach (var (name, original) in comp.Original)
        {
            if (!Factory.TryGetRegistration(name, out var registration))
                continue;

            RemComp(uid, registration.Type);
            if (original != null)
                AddComp(uid, (Component) Copy(name, original));
        }

        if (TryComp<PhysicsComponent>(uid, out var physics) && TryComp<FixturesComponent>(uid, out var fixtures))
        {
            var xform = Transform(uid);
            _physics.SetLinearVelocity(uid, Vector2.Zero, manager: fixtures, body: physics);
            _physics.SetAngularVelocity(uid, 0f, manager: fixtures, body: physics);
            foreach (var (id, data) in comp.Fixtures)
            {
                if (!fixtures.Fixtures.TryGetValue(id, out var fixture))
                    continue;

                _physics.SetCollisionMask(uid, id, fixture, data.Mask, fixtures, physics);
                _physics.SetCollisionLayer(uid, id, fixture, data.Layer, fixtures, physics);
                _physics.SetHard(uid, fixture, data.Hard, fixtures);
            }

            _physics.SetBodyType(uid, comp.BodyType, fixtures, physics, xform);
            _physics.SetBodyStatus(uid, physics, comp.BodyStatus, true);
            _physics.SetFixedRotation(uid, comp.FixedRotation, true, fixtures, physics);
            _physics.SetCanCollide(uid, comp.CanCollide, true, false, fixtures, physics);

            if (comp.Anchored)
                _transform.AnchorEntity(uid, xform);
        }

        RemComp<RevertibleAnimationComponent>(uid);
    }

    private IComponent Copy(string name, IComponent source)
    {
        var copy = (object) Factory.GetComponent(name);
        _serialization.CopyTo(source, ref copy);
        return (IComponent) copy!;
    }

    private float GetDamage(EntityUid uid)
        => _damageableQuery.TryComp(uid, out var damageable)
            ? _damageable.GetTotalDamage((uid, damageable)).Float()
            : 0f;
}
