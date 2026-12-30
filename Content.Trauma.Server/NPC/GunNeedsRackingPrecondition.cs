// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.NPC;
using Content.Server.NPC.HTN.Preconditions;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Events;
using Content.Shared.Weapons.Ranged.Systems;
using JetBrains.Annotations;

namespace Content.Trauma.Server.NPC;

/// <summary>
/// For when the NPC is a gun that needs cycling, racking or its bolt closed.
/// Used by guns that are animated by the wraith.
/// </summary>
[UsedImplicitly]
public sealed partial class GunNeedsRackingPrecondition : HTNPrecondition
{
    [Dependency] private IEntityManager _ent = default!;

    private SharedGunSystem _gun = default!;

    private EntityQuery<BallisticAmmoProviderComponent> _ballisticQuery;
    private EntityQuery<ChamberMagazineAmmoProviderComponent> _chamberQuery;
    private EntityQuery<CartridgeAmmoComponent> _cartridgeQuery;

    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _gun = sysManager.GetEntitySystem<SharedGunSystem>();
        _ballisticQuery = _ent.GetEntityQuery<BallisticAmmoProviderComponent>();
        _chamberQuery = _ent.GetEntityQuery<ChamberMagazineAmmoProviderComponent>();
        _cartridgeQuery = _ent.GetEntityQuery<CartridgeAmmoComponent>();
    }

    public override bool IsMet(NPCBlackboard blackboard)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);

        // Bolt-action and pump guns keep the spent casing on top until cycled
        if (_ballisticQuery.TryComp(owner, out var ballistic))
        {
            return !ballistic.AutoCycle
                   && ballistic.Cycleable
                   && ballistic.Entities.Count > 0
                   && _cartridgeQuery.TryComp(ballistic.Entities[^1], out var casing)
                   && casing.Spent;
        }

        if (!_chamberQuery.TryComp(owner, out var chamber))
            return false;

        if (chamber.BoltClosed == false)
            return true;

        if (_gun.GetChamberEntity(owner) is { } round)
            return _cartridgeQuery.TryComp(round, out var cartridge) && cartridge.Spent;

        var ev = new GetAmmoCountEvent();
        _ent.EventBus.RaiseLocalEvent(owner, ref ev);
        return ev.Count > 0;
    }
}
