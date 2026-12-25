// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Database;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server.Administration.Commands;

[AdminCommand(AdminFlags.Ban)]
public sealed partial class AltExemptionUpdateCommand : IConsoleCommand
{
    [Dependency] private IServerDbManager _dbManager = default!;
    [Dependency] private IPlayerLocator _playerLocator = default!;

    public string Command => "alt_exemption_update";
    public string Description => "Add or remove an alt ban exemption for a player.";
    public string Help => "Usage: alt_exemption_update <player> <alt-player> OR alt_exemption_update <player> remove <alt-player>";

    public async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 2 && args.Length != 3)
        {
            shell.WriteError("Usage: alt_exemption_update <player> <alt-player>");
            shell.WriteError("       alt_exemption_update <player> remove <alt-player>");
            return;
        }

        var remove = args.Length == 3 && args[1].Equals("remove", StringComparison.OrdinalIgnoreCase);
        if (args.Length == 3 && !remove)
        {
            shell.WriteError("Invalid operation. Use 'remove'.");
            return;
        }

        var playerName = args[0];
        var altName = args.Length == 3 ? args[2] : args[1];

        var playerData = await _playerLocator.LookupIdByNameOrIdAsync(playerName);
        if (playerData == null)
        {
            shell.WriteError($"Could not locate player '{playerName}'.");
            return;
        }

        var altData = await _playerLocator.LookupIdByNameOrIdAsync(altName);
        if (altData == null)
        {
            shell.WriteError($"Could not locate alt player '{altName}'.");
            return;
        }

        if (playerData.UserId == altData.UserId)
        {
            shell.WriteError("A player cannot be registered as their own alt.");
            return;
        }

        var success = remove
            ? await _dbManager.RemoveExemptAltAsync(altData.UserId, playerData.UserId)
            : await _dbManager.AddExemptAltAsync(altData.UserId, playerData.UserId);

        if (!success)
        {
            shell.WriteError(remove
                ? $"'{altName}' is not registered as an exempt alt of '{playerName}'."
                : $"Could not add '{altName}' as an exempt alt. It may already be registered.");
            return;
        }

        shell.WriteLine(remove
            ? $"Removed '{altName}' ({altData.UserId}) from exempt alts of '{playerName}'."
            : $"Added '{altName}' ({altData.UserId}) as an exempt alt of '{playerName}'.");
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
            return CompletionResult.FromHint("Player");

        if (args.Length == 2)
            return CompletionResult.FromHintOptions(
                ["remove"],
                "Alt player or operation");

        if (args.Length == 3)
            return CompletionResult.FromHint("Alt player");

        return CompletionResult.Empty;
    }
}

[AdminCommand(AdminFlags.Ban)]
public sealed partial class AltExemptionGetCommand : IConsoleCommand
{
    [Dependency] private IServerDbManager _dbManager = default!;
    [Dependency] private IPlayerLocator _playerLocator = default!;

    public string Command => "alt_exemption_get";
    public string Description => "Show exempt alt accounts for a certain player.";
    public string Help => "Usage: alt_exemption_get <player>";

    public async void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1)
        {
            shell.WriteError("Usage: alt_exemption_get <player>");
            return;
        }

        var playerName = args[0];

        var playerData = await _playerLocator.LookupIdByNameOrIdAsync(playerName);
        if (playerData == null)
        {
            shell.WriteError($"Could not locate player '{playerName}'.");
            return;
        }

        var alts = await _dbManager.GetExemptAltsAsync(playerData.UserId);

        if (alts.Count == 0)
        {
            shell.WriteLine($"'{playerName}' has no exempt alts.");
            return;
        }

        shell.WriteLine($"Exempt alts for '{playerName}':");

        foreach (var altId in alts)
        {
            shell.WriteLine($"- {altId}");
        }
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        if (args.Length == 1)
            return CompletionResult.FromHint("Player");

        return CompletionResult.Empty;
    }
}
