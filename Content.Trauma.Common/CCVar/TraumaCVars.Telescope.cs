// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Trauma.Common.CCVar;

public sealed partial class TraumaCVars
{
    /// <summary>
    /// Whether Look Up must be held instead of toggled.
    /// </summary>
    public static readonly CVarDef<bool> HoldLookUp =
        CVarDef.Create("trauma.hold_look_up", false, CVar.ARCHIVE | CVar.CLIENTONLY);

    /// <summary>
    /// Whether Look Up is active while in harm mode.
    /// </summary>
    public static readonly CVarDef<bool> LookUpInCombat =
        CVarDef.Create("trauma.look_up_in_combat", true, CVar.ARCHIVE | CVar.CLIENTONLY);
}
