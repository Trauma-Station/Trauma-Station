// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Chat;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Stacks;
using Content.Shared.Timing.Components;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.Ghoul;
using Content.Trauma.Shared.Heretic.Components.PathSpecific.Rust;
using Content.Trauma.Shared.Heretic.Events;
using Content.Trauma.Shared.Heretic.Systems;
using Robust.Shared.Player;

namespace Content.Trauma.Shared.Heretic.Rituals;

public abstract partial class SharedHereticRitualSystem
{
    [SubscribeLocalEvent]
    private void OnAddToFleshLimit(Entity<GhoulComponent> ent, ref HereticRitualEffectEvent<AddToFleshGhoulLimit> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) ||
            !TryComp(mind, out FleshHereticMindComponent? fleshMind))
            return;

        fleshMind.Ghouls.Add(ent);
        Dirty(mind, fleshMind);
    }

    [SubscribeLocalEvent]
    private void OnBlackboard(Entity<TransformComponent> ent,
        ref HereticRitualEffectEvent<SetBlackboardValuesRitualEffect> args)
    {
        foreach (var (key, value) in args.Effect.Values)
        {
            args.Ritual.Comp.Blackboard[key] = value;
        }
    }

    [SubscribeLocalEvent]
    private void OnRustDelay(Entity<RustGraspComponent> ent,
        ref HereticRitualEffectEvent<ResetRustGraspDelayEffect> args)
    {
        if (!TryComp(ent, out UseDelayComponent? delay))
            return;

        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        _grasp.ResetRustGraspDelay((ent, ent.Comp, delay), heretic.PathStage, args.Effect.Multiplier);
    }

    [SubscribeLocalEvent]
    private void OnCosmicField(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<SpawnCosmicField> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        _starMark.SpawnCosmicField(ent.Comp.Coordinates, heretic.PathStage, args.Effect.Lifetime);
    }

    [SubscribeLocalEvent]
    private void OnNested(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<NestedRitualEffect> args)
    {
        _effects.TryApplyEffect(ent, args.Effect.Proto, args.Ritual, args.User);
    }

    [SubscribeLocalEvent]
    private void OnIfElse(Entity<HereticRitualComponent> ent, ref HereticRitualEffectEvent<IfElseRitualEffect> args)
    {
        bool result;
        if (_effects.TryConditions(ent, args.Effect.IfConditions, args.Ritual))
            result = _effects.TryEffects(ent, args.Effect.EffectsA, args.Ritual, args.User);
        else if (args.Effect.EffectsB != null)
            result = _effects.TryEffects(ent, args.Effect.EffectsB, args.Ritual, args.User);
        else
            return;

        if (args.Effect.SaveResultKey is { } key)
            args.Ritual.Comp.Blackboard[key] = result;
    }

    [SubscribeLocalEvent]
    private void OnEffects(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<EffectsRitualEffect> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid performer))
            return;

        _effects.ApplyEffects(ent, args.Effect.Effects, args.Ritual, performer);
    }

    [SubscribeLocalEvent]
    private void OnSplit(Entity<HereticRitualComponent> ent,
        ref HereticRitualEffectEvent<SplitIngredientsRitualEffect> args)
    {
        foreach (var (stackEnt, amount) in
                 args.Ritual.Comp.Raiser.GetTargets<KeyValuePair<Entity<StackComponent>, int>>(args.Effect.InputTargets))
        {
            _stack.SetCount(stackEnt.AsNullable(), stackEnt.Comp.Count - amount);
        }
    }

    [SubscribeLocalEvent]
    private void OnBui(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<OpenRuneBuiEffect> args)
    {
        if (!TryGetValue(args.Ritual, Platform, out EntityUid platform))
            return;

        _uiSystem.OpenUi(platform, args.Effect.Key, ent);
    }

    [SubscribeLocalEvent]
    private void OnTeleport(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<TeleportToRuneEffect> args)
    {
        if (!TryGetValue(args.Ritual, Platform, out EntityUid platform))
            return;

        var coords = _transform.GetMapCoordinates(platform);
        _transform.SetMapCoordinates(ent, coords);
    }

    [SubscribeLocalEvent]
    private void OnRemoveRituals(Entity<HereticComponent> ent,
        ref HereticRitualEffectEvent<RemoveRitualsEffect> args)
    {
        _heretic.RemoveRituals(ent.AsNullable(), args.Effect.RitualTags);
    }

    [SubscribeLocalEvent]
    private void OnUpdateKnowledge(Entity<HereticComponent> ent,
        ref HereticRitualEffectEvent<UpdateKnowledgeEffect> args)
    {
        _heretic.UpdateMindKnowledge(ent.AsNullable(), null, args.Effect.Knowledge);
    }

    [SubscribeLocalEvent]
    private void OnGhoulify(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<GhoulifyEffect> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid performer) ||
            !TryGetValue(args.Ritual, Mind, out EntityUid mind))
            return;

        var ghoul = Factory.GetComponent<GhoulComponent>();
        ghoul.TotalHealth = args.Effect.Health;
        ghoul.GiveBlade = args.Effect.GiveBlade;
        ghoul.ChangeHumanoidProfile = args.Effect.ChangeAppearance;
        ghoul.DeathBehavior = args.Effect.DeathBehavior;
        AddComp(ent, ghoul, true);

        var ev = new SetGhoulBoundHereticEvent(performer, mind, args.Ritual);
        RaiseLocalEvent(ent, ref ev);
    }

    [SubscribeLocalEvent]
    private void OnFindLimited(Entity<TransformComponent> ent,
        ref HereticRitualEffectEvent<FindLostLimitedOutputEffect> args)
    {
        if (!_limitQuery.TryComp(args.Ritual, out var limited))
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

        args.Ritual.Comp.Blackboard[args.Effect.Result] = uid;
    }

    [SubscribeLocalEvent]
    private void OnPathSpawn(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<PathBasedSpawnEffect> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        var coords = ent.Comp.Coordinates;

        EntityUid spawned;
        if (heretic.CurrentPath is { } path && args.Effect.Output.TryGetValue(path, out var toSpawn))
            spawned = PredictedSpawnAtPosition(toSpawn, coords);
        else
            spawned = PredictedSpawnAtPosition(args.Effect.FallbackOutput, coords);

        var ev = new RitualEntitySpawnedEvent(spawned);
        RaiseLocalEvent(args.Ritual, ref ev);
    }

    [SubscribeLocalEvent]
    private void OnInvocationCountSpawn(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<InvocationCountBasedSpawn> args)
    {
        var coords = ent.Comp.Coordinates;

        EntityUid spawned;
        if (_ritualQuery.TryComp(args.Ritual, out var ritual) && args.Effect.Output.TryGetValue(ritual.InvokeAmount, out var toSpawn))
            spawned = PredictedSpawnAtPosition(toSpawn, coords);
        else
            spawned = PredictedSpawnAtPosition(args.Effect.FallbackOutput, coords);

        var ev = new RitualEntitySpawnedEvent(spawned);
        RaiseLocalEvent(args.Ritual, ref ev);
    }

    [SubscribeLocalEvent]
    private void OnInvocationMessage(Entity<ActorComponent> ent, ref HereticRitualEffectEvent<InvocationCountBasedMessage> args)
    {
        if (Prototype(args.Ritual)?.ID is not { } id || !_ritualQuery.TryComp(args.Ritual, out var ritual))
            return;

        var baseLoc = $"heretic-ritual-{id}-invoke-amount-message";

        if (!Loc.TryGetString($"{baseLoc}-{ritual.InvokeAmount}", out var msg) && !Loc.TryGetString($"{baseLoc}-fallback", out msg))
            return;

        _chat.ChatMessageToOne(ChatChannel.Server, msg, msg, EntityUid.Invalid, false, ent.Comp.PlayerSession.Channel, Color.Red);
    }

    [SubscribeLocalEvent]
    private void OnSpawn(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<SpawnRitualEffect> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid performer) ||
            !TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        var coords = Transform(ent).Coordinates;
        foreach (var (obj, amount) in args.Effect.Output)
        {
            for (var i = 0; i < amount; i++)
            {
                var spawned = PredictedSpawnAtPosition(obj, coords);

                if (_ghoulQuery.HasComp(spawned) || _tag.HasTag(spawned, args.Effect.ForceMinionTag))
                {
                    heretic.Minions.Add(spawned);
                    var ev = new SetGhoulBoundHereticEvent(performer, mind, args.Ritual);
                    RaiseLocalEvent(spawned, ref ev);
                }

                var ev2 = new RitualEntitySpawnedEvent(spawned);
                RaiseLocalEvent(args.Ritual);
                if (!ev2.CanSpawnMore)
                    return;
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnSacrifice(Entity<MindContainerComponent> ent, ref HereticRitualEffectEvent<SacrificeEffect> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) ||
            !TryComp(mind, out HereticComponent? heretic))
            return;

        var knowledgeGain = 0f;
        var sideknowledgeGain = 0f;

        bool isHeretic;
        EntityUid otherMind;
        HereticComponent? otherHeretic;
        // Don't sacrifice ourselves and don't sacrifice heretics that are attached to other (living) entity
        if (HasComp<HereticBodyComponent>(ent) && ent.Comp.OldMind is { } oldMind && oldMind != mind &&
            TryComp(oldMind, out MindComponent? oldMindComp) && _mind.IsCharacterDeadIc(oldMindComp))
        {
            isHeretic = true;
            otherMind = oldMind;
            otherHeretic = CompOrNull<HereticComponent>(otherMind);
        }
        else
            isHeretic = _heretic.TryGetHereticComponent(ent.AsNullable(), out otherHeretic, out otherMind);

        var (isCommand, isSec) = IsCommandOrSec(ent);
        if (IsSacrificeTarget((mind, heretic), ent))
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

    [SubscribeLocalEvent]
    private void OnLookup(Entity<TransformComponent> ent, ref HereticRitualEffectEvent<LookupRitualEffect> args)
    {
        var look = _lookup.GetEntitiesInRange(ent, args.Effect.Range, args.Effect.Flags);
        args.Ritual.Comp.Blackboard[args.Effect.Result] = look;
    }
}
