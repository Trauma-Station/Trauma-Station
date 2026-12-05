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
    private readonly List<CidrRange> _ipv4Ranges = [];
    private readonly List<CidrRange> _ipv6Ranges = [];

    private readonly TimeSpan _exemptPlaytime;

    private readonly ISawmill _sawmill;

    public IPBlacklist(IConfigurationManager cfg,
        IServerDbManager db,
        IChatManager chatManager,
        ILogManager logManager)
    {
        _cfg = cfg;
        _db = db;
        _chatManager = chatManager;

        _sawmill = logManager.GetSawmill("blacklist");

        var basePath = AppContext.BaseDirectory;

        LoadRanges(Path.Combine(basePath, _cfg.GetCVar(TraumaCVars.IPv4Blacklist)), _ipv4Ranges);
        LoadRanges(Path.Combine(basePath, _cfg.GetCVar(TraumaCVars.IPv6Blacklist)), _ipv6Ranges);
    }

    public async Task<bool> ContainsIP(NetConnectingArgs e)
    {
        // Check Exemption flags, let them skip if they have them.
        var flags = await _db.GetBanExemption(e.UserId);
        if ((flags & (ServerBanExemptFlags.Datacenter | ServerBanExemptFlags.BlacklistedRange)) != 0)
        {
            return false;
        }

        // Check playtime, if 0 we skip this check. If player has more playtime then _exemptPlaytime is configured for then they get to skip this check.
        if (_exemptPlaytime != TimeSpan.Zero)
        {
            var overallTime = (await _db.GetPlayTimes(e.UserId)).Find(p => p.Tracker == PlayTimeTrackingShared.TrackerOverall);
            if (overallTime != null && overallTime.TimeSpent >= _exemptPlaytime)
            {
                return false;
            }
        }

        var ip = e.IP.Address;
        var username = e.UserName;

        var ranges = ip.AddressFamily == AddressFamily.InterNetwork ? _ipv4Ranges : _ipv6Ranges;
        var contains_ip = ranges.Any(range => range.Contains(ip));

        if (contains_ip)
        {
            _chatManager.SendAdminAlert(Loc.GetString("ip-blacklist-blocked", ("player", username)));
        }

        return contains_ip;
    }

    private void LoadRanges(string filename, List<CidrRange> ranges)
    {
        var path = Path.Combine(AppContext.BaseDirectory, filename);

        if (!File.Exists(path))
            throw new FileNotFoundException($"IP blacklist file not found: {path}");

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

        public bool Contains(IPAddress ip)
        {
            var address = ip.GetAddressBytes();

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

            return (address[fullBytes] & mask) == (_network[fullBytes] & mask);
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
