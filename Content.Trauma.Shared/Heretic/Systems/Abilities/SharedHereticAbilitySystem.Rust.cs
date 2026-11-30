// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Medical.Common.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Events;
using Content.Shared.Damage.Systems;
using Content.Shared.Electrocution;
using Content.Shared.Explosion;
using Content.Shared.Maps;
using Content.Shared.Mobs.Components;
using Content.Shared.Physics;
using Content.Shared.Slippery;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Wall;
using Content.Trauma.Common.Weapons;
using Content.Trauma.Common.Wizard;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.PathSpecific.Rust;
using Content.Trauma.Shared.Heretic.Events;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;
using Robust.Shared.Random;

namespace Content.Trauma.Shared.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    [Dependency] private EntityQuery<WallComponent> _wallQuery = default!;
    [Dependency] private EntityQuery<RustedWallComponent> _rustedWallQuery = default!;

    public static readonly ProtoId<ContentTileDefinition> RustTile = "PlatingRust";
    public static readonly EntProtoId StatusEffectStunned = "StatusEffectStunned";

    private readonly HashSet<Entity<FixturesComponent>> _lookupFixtures = new();
    private readonly HashSet<Entity<MobStateComponent>> _lookupMobs = new();

    [SubscribeLocalEvent]
    private void OnModifyDamage(Entity<RustbringerComponent> ent, ref DamageModifyEvent args)
    {
        if (!IsOnRust(ent))
            return;

        args.Damage = DamageSpecifier.ApplyModifierSet(args.Damage, ent.Comp.ModifierSet);
    }

    [SubscribeLocalEvent]
    private void OnBeforeHarmfulAction(Entity<RustbringerComponent> ent, ref BeforeHarmfulActionEvent args)
    {
        if (args.Cancelled || args.Type is not (HarmfulActionType.Disarm or HarmfulActionType.Grab))
            return;

        if (!IsOnRust(ent))
            return;

        args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnElectrocuteAttempt(Entity<RustbringerComponent> ent, ref ElectrocutionAttemptEvent args)
    {
        if (!IsTileRust(Transform(ent).Coordinates, out _))
            return;

        args.Cancel();
    }

    [SubscribeLocalEvent]
    private void OnGetExplosionResists(Entity<RustbringerComponent> ent, ref GetExplosionResistanceEvent args)
    {
        if (!IsOnRust(ent))
            return;

        args.DamageCoefficient *= 0f;
    }

    [SubscribeLocalEvent]
    private void OnSlipAttempt(Entity<RustbringerComponent> ent, ref SlipAttemptEvent args)
    {
        args.NoSlip |= IsOnRust(ent);
    }

    [SubscribeLocalEvent]
    private void OnKnockDownAttempt(EntityUid uid, RustbringerComponent comp, ref KnockDownAttemptEvent args)
    {
        args.Cancelled |= IsOnRust(uid);
    }

    [SubscribeLocalEvent]
    private void OnBeforeStatusEffect(Entity<RustbringerComponent> ent, ref BeforeStatusEffectAddedEvent args)
    {
        if (args.Effect == StatusEffectStunned)
            args.Cancelled |= IsOnRust(ent);
    }

    [SubscribeLocalEvent]
    private void OnBeforeStaminaDamage(Entity<RustbringerComponent> ent, ref BeforeStaminaDamageEvent args)
    {
        args.Cancelled |= IsOnRust(ent);
    }

    public bool IsTileRust(EntityCoordinates coords, [NotNullWhen(true)] out Vector2i? tileCoords)
    {
        tileCoords = null;
        if (!_map.TryFindGridAt(_transform.ToMapCoordinates(coords), out var gridUid, out var mapGrid))
            return false;

        var tileRef = _map.GetTileRef(gridUid, mapGrid, coords);
        var tileDef = (ContentTileDefinition) Tile[tileRef.Tile.TypeId];

        tileCoords = tileRef.GridIndices;
        return tileDef.ID == RustTile;
    }

    public bool IsOnRust(EntityUid uid)
        => IsTileRust(Transform(uid).Coordinates, out _);

    [SubscribeLocalEvent]
    private void OnEntropicPlume(EventHereticEntropicPlume args)
    {
        var uid = args.Performer;

        if (!TryUseAbility(args))
            return;

        var xform = Transform(uid);

        var pos = _transform.GetWorldPosition(xform);

        var mapTarget = _transform.ToMapCoordinates(args.Target);
        var dir = (mapTarget.Position - pos).Normalized();

        var mapPos = new MapCoordinates(pos + dir * args.Offset, xform.MapID);

        RustObjectsInRadius(mapPos, args.Radius, args.TileRune, args.LookupRange, args.RustStrength, true);

        var spawnCoords = _transform.ToCoordinates(xform.ParentUid, mapPos);
        var plume = ShootProjectileSpell(uid, args.Target, args.Proto, args.Speed, null, spawnCoords);

        if (TryComp(plume, out PhysicsComponent? body))
            _physics.SetBodyStatus(plume, body, BodyStatus.OnGround);
    }

    public void RustObjectsInRadius(MapCoordinates mapPos,
        float radius,
        string tileRune,
        float lookupRange,
        int rustStrength,
        bool breakAlreadyRusted)
    {
        var circle = new Circle(mapPos.Position, radius);
        var grids = new List<Entity<MapGridComponent>>();
        var box = Box2.CenteredAround(mapPos.Position, new Vector2(radius, radius));
        _map.FindGridsIntersecting(mapPos.MapId, box, ref grids);

        var tiles = new List<(EntityCoordinates, TileRef, EntityUid, MapGridComponent)>();
        foreach (var grid in grids)
        {
            tiles.AddRange(_map.GetTilesIntersecting(grid.Owner, grid.Comp, circle)
                .Select(x => (_map.GridTileToLocal(grid.Owner, grid.Comp, x.GridIndices), x, grid.Owner, grid.Comp)));
        }

        foreach (var (coords, tileRef, gridUid, mapGrid) in tiles)
        {
            if (CanRustTile((ContentTileDefinition) Tile[tileRef.Tile.TypeId]))
                MakeRustTile(gridUid, mapGrid, tileRef, tileRune);

            foreach (var toRust in Lookup.GetEntitiesInRange(coords, lookupRange, LookupFlags.Static))
            {
                TryMakeRustWall(toRust, rustStrength, breakAlreadyRusted);
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnAggressiveSpread(EventHereticAggressiveSpread args)
    {
        if (!TryUseAbility(args))
            return;

        if (_net.IsClient)
            return;

        var uid = args.Performer;

        Heretic.TryGetHereticComponent(uid, out var heretic, out _);
        var effectiveStrength = MathF.Max(heretic?.PassiveLevel ?? 2, 1);
        var multiplier = heretic?.CurrentPath is null or HereticPath.Rust ? effectiveStrength : 1f;
        multiplier = (multiplier + 3f) / 2f;

        var aoeRadius = MathF.Max(args.AoeRadius, args.AoeRadius * multiplier);
        var range = MathF.Max(args.Range, args.Range * multiplier);

        var mapPos = _transform.GetMapCoordinates(args.Performer);
        var box = Box2.CenteredAround(mapPos.Position, new Vector2(range, range));
        var circle = new Circle(mapPos.Position, range);
        var grids = new List<Entity<MapGridComponent>>();
        _map.FindGridsIntersecting(mapPos.MapId, box, ref grids);

        var tiles = new List<(EntityCoordinates, TileRef, EntityUid, MapGridComponent)>();
        foreach (var grid in grids)
        {
            tiles.AddRange(_map.GetTilesIntersecting(grid.Owner, grid.Comp, circle)
                .Select(x => (_map.GridTileToLocal(grid.Owner, grid.Comp, x.GridIndices), x, grid.Owner, grid.Comp)));
        }

        foreach (var (coords, tileRef, gridUid, mapGrid) in tiles)
        {
            var distanceToCaster = (_transform.ToMapCoordinates(coords).Position - mapPos.Position).Length();
            var chanceOfNotRusting = Math.Clamp((MathF.Max(distanceToCaster, 1f) - 1f) / (aoeRadius - 1f), 0f, 1f);

            if (Random.Prob(chanceOfNotRusting))
                continue;

            if (CanRustTile((ContentTileDefinition) Tile[tileRef.Tile.TypeId]))
                MakeRustTile(gridUid, mapGrid, tileRef, args.TileRune);

            foreach (var toRust in Lookup.GetEntitiesInRange(coords, args.LookupRange, LookupFlags.Static))
            {
                TryMakeRustWall(toRust, args.RustStrength, true);
            }
        }
    }

    public bool CanRustTile(ContentTileDefinition tile)
    {
        return tile.ID != RustTile && !tile.Indestructible &&
               !(tile.DeconstructTools.Count == 0 && tile.Weather);
    }

    public void MakeRustTile(EntityUid gridUid, MapGridComponent mapGrid, TileRef tileRef, EntProtoId tileRune)
    {
        var plating = Tile[RustTile];
        _map.SetTile(gridUid, mapGrid, tileRef.GridIndices, new Tile(plating.TileId));

        // Serverside spawn because it gets randomized sprite offset clientside and predict would break it
        if (_net.IsServer)
            Spawn(tileRune, new EntityCoordinates(gridUid, tileRef.GridIndices));
    }

    public bool TryMakeRustWall(Entity<RustableSurfaceComponent?> ent, int passiveLevel, bool breakAlreadyRusted, EntityUid? user = null)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        if (_rustedWallQuery.TryComp(ent, out var wall))
        {
            if (wall.LifeStage != ComponentLifeStage.Running)
                return true;

            if (!breakAlreadyRusted)
                return false;

            Del(ent);
            return true;
        }

        if (ent.Comp.MinPassiveLevel > passiveLevel)
        {
            if (user is { } uid)
                Popup.PopupEntity(Loc.GetString("heretic-ability-fail-rust-stage-low"), uid, uid);
            return false;
        }

        var targetEntity = ent;

        if (ent.Comp.TransformsInto is { } transformation)
        {
            var xform = Transform(ent);
            var rotation = xform.LocalRotation;
            var coords = xform.Coordinates;

            Del(ent);

            targetEntity =
                PredictedSpawnAttachedTo(transformation, coords, rotation: rotation);
        }

        if (TerminatingOrDeleted(targetEntity) || !_wallQuery.HasComp(targetEntity))
            return false;

        EnsureComp<RustedWallComponent>(targetEntity);

        // If targetEntity is target (which means no transformations were performed) - we add rust overlay
        if (targetEntity == ent)
            EnsureComp<RustOverlayComponent>(targetEntity);

        // Rune gets sprite and offset randomized clientside, predict would break it
        if (_net.IsServer)
            EnsureComp<RustRuneComponent>(targetEntity);
        return true;
    }

    [SubscribeLocalEvent]
    private void OnRustConstruction(EventHereticRustConstruction args)
    {
        if (!TryUseAbility(args, false))
            return;

        var ent = args.Performer;

        if (!IsTileRust(args.Target, out var pos))
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-tile-not-rusted"), ent, ent);
            return;
        }

        var mask = CollisionGroup.LowImpassable | CollisionGroup.MidImpassable | CollisionGroup.HighImpassable |
                   CollisionGroup.Impassable;

        _lookupFixtures.Clear();
        Lookup.GetEntitiesInRange(args.Target, args.ObstacleCheckRange, _lookupFixtures, LookupFlags.Static);
        foreach (var (_, fix) in _lookupFixtures)
        {
            if (fix.Fixtures.All(x => (x.Value.CollisionLayer & (int) mask) == 0))
                continue;

            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-tile-occupied"), ent, ent);
            return;
        }

        var mapCoords = _transform.ToMapCoordinates(args.Target);

        _lookupMobs.Clear();
        Lookup.GetEntitiesInRange(args.Target, args.MobCheckRange, _lookupMobs, LookupFlags.Dynamic);
        foreach (var (entity, _) in _lookupMobs)
        {
            var dir = _transform.GetWorldPosition(entity) - mapCoords.Position;
            if (dir.LengthSquared() < 0.001f)
                continue;
            _throw.TryThrow(entity, dir.Normalized() * args.ThrowRange, args.ThrowSpeed);
            _stun.KnockdownOrStun(entity, args.KnockdownTime);
            if (entity != args.Performer)
                _dmg.TryChangeDamage(entity, args.Damage, targetPart: TargetBodyPart.All);
        }

        args.Handled = true;

        var coords = new EntityCoordinates(args.Target.EntityId, pos.Value);
        var wall = PredictedSpawnAttachedTo(args.RustedWall, coords);

        if (_net.IsServer)
        {
            EnsureComp<RustRuneComponent>(wall); // Rune effect is randomized, breaks with prediction
            RaiseNetworkEvent(new StopTargetingEvent(), args.Performer);
        }

        _audio.PlayPredicted(args.Sound, args.Target, args.Performer);
    }

    [SubscribeLocalEvent]
    private void OnRustCharge(EventHereticRustCharge args)
    {
        if (!args.Target.IsValid(EntityManager) || !TryUseAbility(args))
            return;

        var ent = args.Performer;

        var xform = Transform(ent);

        if (!IsTileRust(xform.Coordinates, out _))
        {
            Popup.PopupEntity(Loc.GetString("heretic-ability-fail-tile-underneath-not-rusted"), ent, ent);
            return;
        }

        var ourCoords = _transform.ToMapCoordinates(args.Target);
        var targetCoords = _transform.GetMapCoordinates(ent, xform);

        if (ourCoords.MapId != targetCoords.MapId)
            return;

        var dir = ourCoords.Position - targetCoords.Position;

        if (dir.LengthSquared() < 0.001f)
            return;

        RemComp<KnockedDownComponent>(ent);
        EnsureComp<RustChargeComponent>(ent).HadAoeRust = EnsureComp<RustObjectsInRadiusComponent>(ent, out _);
        _throw.TryThrow(ent, dir.Normalized() * args.Distance, args.Speed, playSound: false, doSpin: false);

        args.Handled = true;
    }
}
