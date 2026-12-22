// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Roles;
namespace Content.Trauma.Server.MindRoleOnSpawn;

/// <summary>
/// Gives security SecurityAligned mind role when they spawn, but not HoS (intentional)
/// </summary>

public sealed partial class SecurityAlignedOnSpawn : EntitySystem
{
    [Dependency] private SharedMindSystem _mind = null!;
    [Dependency] private SharedRoleSystem _role = null!;

    private static readonly EntProtoId MindRole = "MindRoleSecurityAligned";
    private static readonly HashSet<ProtoId<JobPrototype>> Jobs = [ "SecurityOfficer", "SecurityCadet", "Warden", "Detective",];

    [SubscribeLocalEvent]

    private void OnSpawnComplete(PlayerSpawnCompleteEvent args)
    {
        if (args.JobId is not { } job || !Jobs.Contains(job))
            return;
        if (!_mind.TryGetMind(args.Mob, out var mindId, out var mind))
            return;

        _role.MindAddRole(mindId, MindRole, mind);
    }

}
