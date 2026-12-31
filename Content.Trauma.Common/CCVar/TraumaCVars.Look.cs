// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Trauma.Common.CCVar;

public sealed partial class TraumaCVars
{
    /// <summary>
    /// Whether Look must be held instead of toggled.
    /// </summary>
    public static readonly CVarDef<bool> HoldLook =
        CVarDef.Create("trauma.hold_look", false, CVar.ARCHIVE | CVar.CLIENTONLY);

    /// <summary>
    /// Whether Look is active while in harm mode.
    /// </summary>
    public static readonly CVarDef<bool> LookInCombat =
        CVarDef.Create("trauma.look_in_combat", true, CVar.ARCHIVE | CVar.CLIENTONLY);
}
