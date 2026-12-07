// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Trauma.Shared.Lockers;

namespace Content.Trauma.Shared.EntityEffects;

/// <summary>
/// Enables/disables alert level lock
/// </summary>
public sealed partial class SetAlertLevelLockEnabled : EntityEffectBase<SetAlertLevelLockEnabled>
{
    [DataField]
    public bool Value = true;
}

public sealed partial class SetAlertLevelLockEnabledEffectSystem : EntityEffectSystem<StationAlertLevelLockComponent, SetAlertLevelLockEnabled>
{
    protected override void Effect(Entity<StationAlertLevelLockComponent> ent, ref EntityEffectEvent<SetAlertLevelLockEnabled> args)
    {
        ent.Comp.Enabled = args.Effect.Value;
        Dirty(ent);
    }
}
