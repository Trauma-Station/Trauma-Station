// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Trauma.Shared.NPC;
using Robust.Shared.Enums;
using Robust.Shared.Player;

namespace Content.Trauma.Server.NPC;

public sealed partial class ReturnToNpcSystem : EntitySystem
{
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NPCSystem _npc = default!;

    private readonly List<Entity<ReturnToNpcComponent>> _left = new();

    [SubscribeLocalEvent]
    private void OnDetached(Entity<ReturnToNpcComponent> ent, ref PlayerDetachedEvent args)
    {
        // Handled next tick so we don't move the mind in the middle of ghosting
        _left.Add(ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var ent in _left)
        {
            if (TerminatingOrDeleted(ent)
                || HasComp<ActorComponent>(ent)
                || !HasComp<HTNComponent>(ent) // Leave crew and other non-NPCs alone
                || !_mind.TryGetMind(ent.Owner, out var mindId, out var mind))
                continue;

            var disconnected = mind.UserId is not { } userId
                               || !_player.TryGetSessionById(userId, out var session)
                               || session.Status == SessionStatus.Disconnected;

            if (disconnected ? !ent.Comp.OnDisconnect : !ent.Comp.OnGhost)
                continue;

            // Keep the mind on disconnect so rejoining puts them back in
            if (!disconnected)
                _mind.TransferTo(mindId, mind.VisitingEntity);

            if (!_mobState.IsIncapacitated(ent))
                _npc.WakeNPC(ent);
        }

        _left.Clear();
    }
}
