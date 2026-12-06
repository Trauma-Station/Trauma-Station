using Content.Trauma.Common.CCVar;

namespace Content.Server.Connection;

public sealed partial class ConnectionManager
{
    private IPBlacklist _ip_blacklist = default!;

    private void InitializeIPBlacklist()
    {
        _ip_blacklist = new IPBlacklist(
            _cfg,
            _db,
            _chatManager,
            _logManager);
    }
}
