using Content.Server.Chat.Managers;
using Content.Trauma.Common.CCVar;
using Content.Server.Database;
using Content.Shared.Players.PlayTimeTracking;
using Robust.Shared.Configuration;
using Robust.Shared.Network;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using Robust.Shared.Utility;

namespace Content.Server.Connection;
public sealed class IPBlacklist
{
    private readonly IConfigurationManager _cfg;
    private readonly IServerDbManager _db;
    private readonly IChatManager _chatManager;

    // IPv4 list
    private List<CidrRange> _ipv4Ranges = [];
    private string _ipv4Path = string.Empty;

    // IPv6 list
    private List<CidrRange> _ipv6Ranges = [];
    private string _ipv6Path = string.Empty;

    // Cooldowns
    private readonly Dictionary<Guid, DateTime> _alertCooldowns = [];
    private static readonly TimeSpan AlertCooldown = TimeSpan.FromMinutes(2);

    private readonly ISawmill _sawmill;

    public IPBlacklist(IConfigurationManager cfg,
        IServerDbManager db,
        IChatManager chatManager,
        ILogManager logManager)
    {
        _cfg = cfg;
        _db = db;
        _chatManager = chatManager;

        _sawmill = logManager.GetSawmill("ip_blacklist");
    }

    public async Task<bool> ContainsIP(NetConnectingArgs e)
    {
        if (!_cfg.GetCVar(TraumaCVars.IPBlacklistEnabled))
            return false;

        EnsureBlacklistsLoaded();

        var ip = e.IP.Address;
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();

        var ranges = ip.AddressFamily == AddressFamily.InterNetwork
            ? _ipv4Ranges
            : _ipv6Ranges;

        // If IP isn't blacklisted, everything gud
        if (!ranges.Any(range => range.Contains(ip.GetAddressBytes())))
            return false;

        // If player has exemption, everything oki
        var flags = await _db.GetBanExemption(e.UserId);
        if ((flags & (ServerBanExemptFlags.Datacenter | ServerBanExemptFlags.BlacklistedRange)) != 0)
            return false;

        // If enough playtime, everything fine
        var exemptPlaytimeMinutes = _cfg.GetCVar(TraumaCVars.IPBlacklistExemptPlaytime);
        if (exemptPlaytimeMinutes > 0)
        {
            var overallTime = (await _db.GetPlayTimes(e.UserId)).Find(p => p.Tracker == PlayTimeTrackingShared.TrackerOverall);
            if (overallTime != null && overallTime.TimeSpent >= TimeSpan.FromMinutes(exemptPlaytimeMinutes))
                return false;
        }

        var now = DateTime.UtcNow;
        if (!_alertCooldowns.TryGetValue(e.UserId, out var lastAlert) || now - lastAlert >= AlertCooldown)
        {
            _alertCooldowns[e.UserId] = now;
            _chatManager.SendAdminAlert(
                Loc.GetString("ip-blacklist-blocked", ("player", e.UserName)));
        }

        return true;
    }

    private void EnsureBlacklistsLoaded()
    {
        var ipv4Path = _cfg.GetCVar(TraumaCVars.IPv4Blacklist);
        var ipv6Path = _cfg.GetCVar(TraumaCVars.IPv6Blacklist);

        if (_ipv4Path != ipv4Path)
        {
            _ipv4Ranges = LoadBlacklist(ipv4Path);
            _ipv4Path = ipv4Path;
        }

        if (_ipv6Path != ipv6Path)
        {
            _ipv6Ranges = LoadBlacklist(ipv6Path);
            _ipv6Path = ipv6Path;
        }
    }

    private List<CidrRange> LoadBlacklist(string filename)
    {
        var ranges = new List<CidrRange>();
        var path = Path.Combine(AppContext.BaseDirectory, filename);

        if (!File.Exists(path))
        {
            _sawmill.Error($"IP blacklist file not found: {path}");
            return ranges;
        }

        foreach (var line in File.ReadLines(path))
        {
            var cidr = line.Trim();

            if (string.IsNullOrWhiteSpace(cidr) || cidr.StartsWith('#'))
                continue;

            if (CidrRange.TryParse(cidr, out var range))
                ranges.Add(range);
            else
                _sawmill.Error($"Invalid CIDR: {cidr} while parsing blacklist file {path}");
        }

        _sawmill.Info($"Loaded IP blacklist file: {path}");
        return ranges;
    }

    // Could be faster with a Trie data structure, but good enough for now
    private readonly struct CidrRange
    {
        private readonly byte[] _network;
        private readonly int _prefixLength;

        private CidrRange(IPAddress network, int prefixLength)
        {
            _network = network.GetAddressBytes();
            _prefixLength = prefixLength;
        }

        public bool Contains(ReadOnlySpan<byte> address)
        {
            if (address.Length != _network.Length)
                return false;

            var fullBytes = _prefixLength / 8;
            var remainingBits = _prefixLength % 8;

            for (var i = 0; i < fullBytes; i++)
            {
                if (address[i] != _network[i])
                    return false;
            }

            if (remainingBits == 0)
                return true;

            var mask = (byte) (0xFF << (8 - remainingBits));

            return (address[fullBytes] & mask) ==
                   (_network[fullBytes] & mask);
        }

        public static bool TryParse(string cidr, out CidrRange range)
        {
            range = default;

            var parts = cidr.Split('/');

            if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var network) || !int.TryParse(parts[1], out var prefixLength))
                return false;

            var maxPrefix = network.AddressFamily switch
            {
                AddressFamily.InterNetwork => 32,
                AddressFamily.InterNetworkV6 => 128,
                _ => -1
            };

            if (maxPrefix < 0 || prefixLength < 0 || prefixLength > maxPrefix)
                return false;

            range = new CidrRange(network, prefixLength);
            return true;
        }
    }
}
