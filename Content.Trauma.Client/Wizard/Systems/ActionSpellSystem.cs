// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Common.Wizard;

namespace Content.Trauma.Client.Wizard.Systems;

public sealed partial class ActionSpellSystem : CommonActionSpellSystem
{
    [Dependency] private CommonActionTargetMarkSystem _mark = default!;

    public override event Action? StopTargeting;

    [SubscribeNetworkEvent]
    private void OnStopTargeting(StopTargetingEvent msg)
    {
        StopTargeting?.Invoke();
    }

    public override void SetSwapSecondaryTarget(EntityUid user, EntityUid? target, EntityUid action)
    {
        if (!TryComp<LockOnMarkActionComponent>(action, out var lockOn))
            return;

        var actionLockOn = (action, lockOn);

        if (target == null || user == target)
        {
            _mark.SetMark(actionLockOn, null);
            RaisePredictiveEvent(new SetSwapSecondaryTargetEvent(GetNetEntity(action), null));
            return;
        }

        _mark.SetMark(actionLockOn, target);
        RaisePredictiveEvent(new SetSwapSecondaryTargetEvent(GetNetEntity(action), GetNetEntity(target.Value)));
    }
}
