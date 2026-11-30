// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Common.Wizard;

public abstract partial class CommonActionSpellSystem : EntitySystem
{
    public abstract event Action? StopTargeting;

    public abstract void SetSwapSecondaryTarget(EntityUid user, EntityUid? target, EntityUid action);
}
