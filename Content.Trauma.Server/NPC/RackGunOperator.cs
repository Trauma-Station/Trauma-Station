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
    [Dependency] private IEntityManager _entManager = default!;

    private SharedGunSystem _gun = default!;

    public override void Initialize(IEntitySystemManager sysManager)
    {
        base.Initialize(sysManager);
        _gun = sysManager.GetEntitySystem<SharedGunSystem>();
    }

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        if (_entManager.TryGetComponent<BallisticAmmoProviderComponent>(owner, out var ballistic))
        {
            _gun.CycleBallistic((owner, ballistic));
            return HTNOperatorStatus.Finished;
        }

        if (!_entManager.TryGetComponent<ChamberMagazineAmmoProviderComponent>(owner, out var chamber))
            return HTNOperatorStatus.Failed;

        if (chamber.BoltClosed == false)
            _gun.SetBoltClosed(owner, chamber, true);

        else
            _gun.UseChambered(owner, chamber);

        return HTNOperatorStatus.Finished;
    }
}
