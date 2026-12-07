// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using Content.Server.Chat.Managers;
using Content.Server.Revolutionary.Components;
using Content.Shared.Chat;
using Content.Shared.Mind;
using Content.Trauma.Server.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.Side;
using Content.Trauma.Shared.Heretic.Rituals;
using Robust.Server.Player;
using Robust.Shared.Random;

namespace Content.Trauma.Server.Heretic.Systems;

public sealed partial class HereticRitualSystem : SharedHereticRitualSystem
{
    [Dependency] private HereticRuleSystem _rule = default!;
    [Dependency] private IRobustRandom _rand = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IChatManager _chat = default!;

    [Dependency] private EntityQuery<CommandStaffComponent> _commandQuery = default!;
    [Dependency] private EntityQuery<SecurityStaffComponent> _secQuery = default!;

    protected override (bool isCommand, bool isSec) IsCommandOrSec(EntityUid uid)
    {
        return (_commandQuery.HasComp(uid), _secQuery.HasComp(uid));
    }

    protected override void SpawnHereticInfluence(int amount = 1)
    {
        _rule.SpawnInfluence(amount);
    }

    [SubscribeLocalEvent]
    private void OnKnowledgeInit(Entity<HereticKnowledgeRitualComponent> ent, ref MapInitEvent args)
    {
        SelectKnowledgeIngredients(ent);
    }

    private bool SelectKnowledgeIngredients(Entity<HereticKnowledgeRitualComponent> ent)
    {
        if (ent.Comp.Ingredients.Count > 0)
            return true;

        foreach (var (id, rolls) in ent.Comp.Datasets)
        {
            var dataset = ProtoMan.Index(id);
            for (var i = 0; i < rolls; i++)
            {
                var cond = _rand.Pick(dataset.Values);
                if (!ent.Comp.Ingredients.TryAdd(cond, 1))
                    ent.Comp.Ingredients[cond]++;
            }

            Dirty(ent);
        }

        return ent.Comp.Ingredients.Count > 0;
    }

    [SubscribeLocalEvent]
    private void OnSetOwner(Entity<HereticKnowledgeRitualComponent> ent, ref HereticRitualOwnerSetEvent args)
    {
        if (!SelectKnowledgeIngredients(ent))
            return;

        var userId = CompOrNull<MindComponent>(args.Owner)?.UserId;
        if (!_player.TryGetSessionById(userId, out var session))
            return;

        var sb = new StringBuilder();
        foreach (var (cond, amount) in ent.Comp.Ingredients)
        {
            sb.Append($"{Loc.GetString(ProtoMan.Index(cond).Condition.FailMessage ?? ent.Comp.FallbackIngredientName)} x{amount} ");
        }

        sb.Remove(sb.Length - 1, 1);

        var str = Loc.GetString("heretic-ritual-knowledge-items", ("itemlist", sb.ToString()));
        _chat.ChatMessageToOne(ChatChannel.Server, str, str, default, false, session.Channel, Color.Green);
    }
}
