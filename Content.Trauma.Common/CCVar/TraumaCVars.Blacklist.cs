// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Trauma.Common.CCVar;

public sealed partial class TraumaCVars
{
    /// <summary>
    /// Whether to enable IP blacklisting.
    /// </summary>
    public static readonly CVarDef<bool> IPBlacklistEnabled =
        CVarDef.Create("trauma.ip_blacklist_enabled", false, CVar.SERVERONLY);

    /// <summary>
    /// Amount of playtime, in minutes, needed to be exempt from IP blacklisting. 0 to disable.
    /// </summary>
    public static readonly CVarDef<uint> IPBlacklistExemptPlaytime =
        CVarDef.Create("trauma.ip_blacklist_exempt_playtime", 0u, CVar.SERVERONLY);

    /// <summary>
    /// Path from BaseDirectory to text file containing IPv4 CIDR ranges to blacklist.
    /// </summary>
    public static readonly CVarDef<string> IPv4Blacklist =
        CVarDef.Create("trauma.ipv4_blacklist", string.Empty, CVar.SERVERONLY);

    /// <summary>
    /// Path from BaseDirectory to text file containing IPv6 CIDR ranges to blacklist.
    /// </summary>
    public static readonly CVarDef<string> IPv6Blacklist =
        CVarDef.Create("trauma.ipv6_blacklist", string.Empty, CVar.SERVERONLY);
}
