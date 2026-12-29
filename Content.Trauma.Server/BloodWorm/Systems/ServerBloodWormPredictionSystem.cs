// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.BloodWorm;
using Content.Shared.DoAfter;
using Content.Trauma.Shared.BloodWorm.Components;

namespace Content.Trauma.Server.BloodWorm.Systems;

public sealed partial class ServerBloodWormPredictionSystem : SharedBloodWormPredictionSystem
{
    [Dependency] private BloodWormSystem _worms = default!;

    protected override bool PrepareInvade(EntityUid worm, EntityUid target) => _worms.TryPrepareInvade(worm, target);
    protected override bool PrepareLeech(EntityUid worm, EntityUid target) => _worms.CanStartLeech(worm, target);
    protected override void LeechStarted(EntityUid worm, DoAfterId? id) => _worms.SetLeechDoAfter(worm, id);
    protected override bool CanLeaveHost(EntityUid host) => _worms.CanLeaveHost(host);
    protected override void LeaveDeadHost(EntityUid host) => _worms.TryLeaveHost(host);
    protected override bool TrySpendSpit(Entity<BloodWormResourceComponent> ent, float amount) => _worms.TryPrepareSpit(ent, amount);
    protected override bool TrySpendHealing(Entity<BloodWormResourceComponent> ent, float amount) => _worms.TryPrepareHealing(ent, amount);
    protected override bool TryPrepareMature(Entity<BloodWormResourceComponent> ent) => _worms.TryPrepareMature(ent);
    protected override void FinishMature(EntityUid worm) => _worms.FinishMature(worm);
}
