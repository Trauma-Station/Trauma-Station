// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Stacks;
using Content.Trauma.Shared.ComplexEffects;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.Ghoul;
using Content.Trauma.Shared.Heretic.Events;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.Rituals;

public abstract partial class SharedHereticRitualSystem
{
    [SubscribeLocalEvent]
    private void OnSplit(Entity<HereticRitualComponent> ent, ref ComplexEffectEvent<SplitIngredientsRitualEffect> args)
    {
        foreach (var (stackEnt, amount) in
                 args.Raiser.Comp.Raiser.GetTargets<KeyValuePair<Entity<StackComponent>, int>>(args.Effect.InputTargets))
        {
            _stack.SetCount(stackEnt.AsNullable(), stackEnt.Comp.Count - amount);
        }
    }

    [SubscribeLocalEvent]
    private void OnTeleport(Entity<TransformComponent> ent, ref ComplexEffectEvent<TeleportToRuneEffect> args)
    {
        if (!_raiser.TryGetValue(args.Raiser, Platform, out EntityUid platform))
            return;

        var coords = _transform.GetMapCoordinates(platform);
        _transform.SetMapCoordinates(ent, coords);
    }

    [SubscribeLocalEvent]
    private void OnGhoulify(Entity<TransformComponent> ent, ref ComplexEffectEvent<GhoulifyEffect> args)
    {
        if (args.User is not { } user)
            return;

        if (!_raiser.TryGetValue(args.Raiser, Mind, out EntityUid mind))
            return;

        var ghoul = Factory.GetComponent<GhoulComponent>();
        ghoul.TotalHealth = args.Effect.Health;
        ghoul.GiveBlade = args.Effect.GiveBlade;
        ghoul.ChangeHumanoidProfile = args.Effect.ChangeAppearance;
        ghoul.DeathBehavior = args.Effect.DeathBehavior;
        AddComp(ent, ghoul, true);

        var ev = new SetGhoulBoundHereticEvent(user, mind, args.Raiser);
        RaiseLocalEvent(ent, ref ev);
    }

    [SubscribeLocalEvent]
    private void OnFindLimited(Entity<TransformComponent> ent, ref ComplexEffectEvent<FindLostLimitedOutputEffect> args)
    {
        if (!_limitQuery.TryComp(args.Raiser, out var limited))
            return;

        var coords = _transform.GetMapCoordinates(ent);
        EntityUid? selected = null;
        var maxDist = args.Effect.MinRange;

        foreach (var output in limited.LimitedOutput)
        {
            var outCoords = _transform.GetMapCoordinates(output);
            if (outCoords.MapId != coords.MapId)
            {
                selected = output;
                break;
            }

            var dist = (coords.Position - outCoords.Position).Length();

            if (dist < args.Effect.MinRange)
                continue;

            if (dist < maxDist)
                continue;

            maxDist = dist;
            selected = output;
        }

        if (selected is not { } uid)
            return;

        args.Raiser.Comp.Blackboard[args.Effect.Result] = uid;
    }

    [SubscribeLocalEvent]
    private void OnSacrifice(Entity<MindContainerComponent> ent, ref ComplexEffectEvent<SacrificeEffect> args)
    {
        if (!_raiser.TryGetValue(args.Raiser, Mind, out EntityUid mind) ||
            !TryComp(mind, out HereticComponent? heretic))
            return;

        var knowledgeGain = 0f;
        var sideknowledgeGain = 0f;

        bool isHeretic;
        EntityUid otherMind;
        HereticComponent? otherHeretic;
        // Don't sacrifice ourselves and don't sacrifice heretics that are attached to other (living) entity
        if (HasComp<HereticBodyComponent>(ent) && ent.Comp.LastMind is { } lastMind && lastMind != mind &&
            TryComp(lastMind, out MindComponent? lastMindComp) && _mind.IsCharacterDeadIc(lastMindComp))
        {
            isHeretic = true;
            otherMind = lastMind;
            otherHeretic = CompOrNull<HereticComponent>(otherMind);
        }
        else
            isHeretic = _heretic.TryGetHereticComponent(ent.AsNullable(), out otherHeretic, out otherMind);

        var (isCommand, isSec) = IsCommandOrSec(ent);
        if (_heretic.IsSacrificeTarget((mind, heretic), ent))
        {
            knowledgeGain += 2f;
            if (isSec || isCommand || isHeretic)
                sideknowledgeGain += 1f;
        }
        else if (isHeretic)
        {
            knowledgeGain += 2f;
            sideknowledgeGain += 1f;
        }

        _gibbing.Gib(ent);

        if (otherHeretic != null)
            RemCompDeferred(otherMind, otherHeretic);

        if (knowledgeGain == 0f && sideknowledgeGain == 0f)
            return;

        var ev = new IncrementHereticObjectiveProgressEvent(args.Effect.SacrificeObjective);
        RaiseLocalEvent(mind, ref ev);

        if (isCommand)
        {
            var ev2 = new IncrementHereticObjectiveProgressEvent(args.Effect.SacrificeHeadObjective);
            RaiseLocalEvent(mind, ref ev2);
        }

        _heretic.UpdateMindKnowledge((mind, heretic), null, new()
        {
            { SharedHereticSystem.Currency, knowledgeGain },
            { SharedHereticSystem.SideCurrency, sideknowledgeGain },
        });

        heretic.SacrificeTracker++;
        if (heretic.MaxSacrificeInfluenceSpawn < heretic.SacrificeTracker)
            return;

        SpawnHereticInfluence();
    }
}
