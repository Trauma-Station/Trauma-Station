// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using JetBrains.Annotations;

namespace Content.Trauma.Server.NPC;

/// <summary>
/// Cycles, racks or closes the bolt of the NPC's own gun.
/// </summary>
[UsedImplicitly]
public sealed partial class RackGunOperator : HTNOperator
{
    [Dependency] private IEntityManager _ent = default!;

    private SharedGunSystem _gun = default!;

    private EntityQuery<BallisticAmmoProviderComponent> _ballisticQuery;
    private EntityQuery<ChamberMagazineAmmoProviderComponent> _chamberQuery;

    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _gun = sysManager.GetEntitySystem<SharedGunSystem>();
        _ballisticQuery = _ent.GetEntityQuery<BallisticAmmoProviderComponent>();
        _chamberQuery = _ent.GetEntityQuery<ChamberMagazineAmmoProviderComponent>();
    }

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (_ballisticQuery.TryComp(owner, out var ballistic))
        {
            _gun.CycleBallistic((owner, ballistic));
            return HTNOperatorStatus.Finished;
        }

        if (!_chamberQuery.TryComp(owner, out var chamber))
            return HTNOperatorStatus.Failed;

        if (chamber.BoltClosed == false)
            _gun.SetBoltClosed(owner, chamber, true);
        else
            _gun.UseChambered(owner, chamber);

        return HTNOperatorStatus.Finished;
    }
}
