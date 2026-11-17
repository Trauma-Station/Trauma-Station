// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared.Chat;
using Content.Shared.Coordinates;
using Content.Shared.EntityConditions;
using Content.Shared.Examine;
using Content.Shared.Gibbing;
using Content.Shared.Interaction;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Mind;
using Content.Shared.Popups;
using Content.Shared.Stacks;
using Content.Shared.Tag;
using Content.Shared.Verbs;
using Content.Shared.Whitelist;
using Content.Trauma.Shared.BackStab;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Components.Ghoul;
using Content.Trauma.Shared.Heretic.Curses;
using Content.Trauma.Shared.Heretic.Curses.Components;
using Content.Trauma.Shared.Heretic.Systems;
using Content.Trauma.Shared.Heretic.Systems.Abilities;
using Content.Trauma.Shared.Heretic.Systems.PathSpecific.Cosmos;
using Content.Trauma.Shared.Heretic.Systems.PathSpecific.Flesh;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;

namespace Content.Trauma.Shared.Heretic.Rituals;

public abstract partial class SharedHereticRitualSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private ISharedChatManager _chat = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedUserInterfaceSystem _uiSystem = default!;
    [Dependency] private SharedStackSystem _stack = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private GibbingSystem _gibbing = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private HereticRitualEffectSystem _effects = default!;
    [Dependency] private BackStabSystem _backStab = default!;
    [Dependency] private SharedStarMarkSystem _starMark = default!;
    [Dependency] private SharedMansusGraspSystem _grasp = default!;
    [Dependency] private SharedHereticAbilitySystem _ability = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    [Dependency] private SharedHereticCurseSystem _curse = default!;
    [Dependency] private FleshGraspSystem _fleshGrasp = default!;
    [Dependency] private SharedGhoulSystem _ghoul = default!;
    [Dependency] private SharedMindSystem _mind = default!;

    [Dependency] private EntityQuery<HereticRitualComponent> _ritualQuery = default!;
    [Dependency] private EntityQuery<LimitedRitualComponent> _limitQuery = default!;
    [Dependency] private EntityQuery<GhoulComponent> _ghoulQuery = default!;
    [Dependency] private EntityQuery<StackComponent> _stackQuery = default!;

    public static SoundSpecifier RitualSuccessSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/castsummon.ogg")
    {
        Params = AudioParams.Default.WithVolume(-3f)
    };

    public const string Performer = "Performer";
    public const string Mind = "Mind";
    public const string Platform = "Platform";
    public const string CancelString = "CancelString";

    #region Helpers

    public void SetOwner(Entity<HereticRitualComponent?> ent, EntityUid owner)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.RitualOwner = owner;
        Dirty(ent);

        var ev = new HereticRitualOwnerSetEvent(owner);
        RaiseLocalEvent(ent, ref ev);
    }

    protected virtual (bool isCommand, bool isSec) IsCommandOrSec(EntityUid uid)
    {
        return (false, false);
    }

    protected virtual void SpawnHereticInfluence(int amount = 1)
    {
    }

    private bool IsSacrificeTarget(Entity<HereticComponent> heretic, EntityUid target)
    {
        return heretic.Comp.SacrificeTargets.Any(x => x.Entity == GetNetEntity(target));
    }

    private void CancelCondition<T>(Entity<HereticRitualRaiserComponent> ent,
        ref HereticRitualConditionEvent<T> ev,
        string? cancelString = null)
        where T : EntityConditionBase<T>
    {
        ev.Result = false;

        if (cancelString != null)
            ent.Comp.Blackboard[CancelString] = cancelString;
    }

    public bool TryGetValue<T>(Entity<HereticRitualRaiserComponent> ent, string key, [NotNullWhen(true)] out T? value)
    {
        if (ent.Comp.Blackboard.TryGetValue(key, out var val))
        {
            value = (T) val;
            return true;
        }

        value = default;
        return false;
    }

    [SubscribeLocalEvent]
    private void OnLimitedSpawned(Entity<LimitedRitualComponent> ent, ref RitualEntitySpawnedEvent args)
    {
        ent.Comp.LimitedOutput.Add(args.Spawned);
        Dirty(ent);

        if (ent.Comp.LimitedOutput.Count >= ent.Comp.Limit)
            args.CanSpawnMore = false;
    }

    [SubscribeLocalEvent]
    private void OnLimitedAttempt(Entity<LimitedRitualComponent> ent, ref HereticRitualInvokeAttemptEvent args)
    {
        if (args.Handled && !args.Result)
            return;

        ent.Comp.LimitedOutput = ent.Comp.LimitedOutput.Where(Exists).ToHashSet();
        Dirty(ent, ent.Comp);

        // In case this is a ghoul creation ritual, we try to free up some space
        var difference = ent.Comp.LimitedOutput.Count + ent.Comp.LimitGhoulCleanupIterations - ent.Comp.Limit;
        if (difference > 0)
        {
            for (var i = 0; i < difference; i++)
            {
                if (!ent.Comp.LimitedOutput.Any(x => _ghoul.TryKillAndDeconvertInactiveGhoul(x)))
                    break;
            }
        }

        if (ent.Comp.LimitedOutput.Count < ent.Comp.Limit)
            return;

        args.Handled = true;

        if (ent.Comp.LimitReachedEffects is { } limitReachedEffects)
            args.Result = _effects.TryEffects(ent, limitReachedEffects, args.Ritual, args.User);
        else
        {
            args.Ritual.Comp1.Blackboard[CancelString] = Loc.GetString("heretic-ritual-fail-limit");
            args.Result = false;
        }
    }

    private bool TryDoRitual(Entity<HereticRitualRaiserComponent, HereticRitualComponent> ent, EntityUid user)
    {
        var ev = new HereticRitualInvokeAttemptEvent(user, ent);
        RaiseLocalEvent(ent, ref ev);

        if (ev.Result)
            return true;
        else if (ev.Handled)
            return false;

        return _effects.TryEffects(ent, ent.Comp2.Effects, ent, user);
    }

    private void SetupBlackboard(Entity<HereticRitualRaiserComponent, HereticRitualComponent> ent,
        EntityUid performer,
        EntityUid mind,
        EntityUid platform)
    {
        ent.Comp1.Blackboard.Clear();
        ent.Comp1.Blackboard[Performer] = performer;
        ent.Comp1.Blackboard[Mind] = mind;
        ent.Comp1.Blackboard[Platform] = platform;
        if (ent.Comp2.CancelLoc is { } loc)
            ent.Comp1.Blackboard[CancelString] = Loc.GetString(loc);
    }

    #endregion

    #region RitualRuneEvents

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<HereticRitualRuneComponent> ent, ref GetVerbsEvent<AlternativeVerb> args)
    {
        if (!args.CanInteract || !args.CanAccess)
            return;

        if (args.Using is not { } item)
            return;

        if (GetCurseVerb(item, args.User, ent) is { } curseVerb)
            args.Verbs.Add(curseVerb);

        if (GetFleshGraspVerb(item, args.User, ent) is { } fleshVerb)
            args.Verbs.Add(fleshVerb);
    }

    private AlternativeVerb? GetFleshGraspVerb(EntityUid item, EntityUid user, EntityUid rune)
    {
        if (!_heretic.TryGetHereticComponent(user, out var heretic, out var mind) ||
            !HasComp<FleshHereticMindComponent>(mind))
            return null;

        if (!HasComp<FleshGraspComponent>(item))
            return null;

        AlternativeVerb verb = new()
        {
            Text = Loc.GetString("heretic-flesh-grasp-recall-ghoul"),
            Icon = new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/mansus_grasp.rsi"), "icon"),
            Act = () => _fleshGrasp.OpenUi(rune, (mind, heretic), user),
        };

        return verb;
    }

    private AlternativeVerb? GetCurseVerb(EntityUid item, EntityUid user, EntityUid rune)
    {
        if (!_heretic.IsHereticOrGhoul(user))
            return null;

        if (!TryComp(item, out HereticCurseProviderComponent? provider))
            return null;

        if (!_toggle.IsActivated(item))
            return null;

        AlternativeVerb verb = new()
        {
            Text = Loc.GetString("heretic-curse-provider-curse"),
            Icon = new SpriteSpecifier.Rsi(new ResPath("_Goobstation/Heretic/book_morbus.rsi"), "icon-on"),
            Act = () => _curse.CurseCrewmember((item, provider), rune, user, true),
        };

        return verb;
    }

    [SubscribeLocalEvent]
    private void OnInteract(Entity<HereticRitualRuneComponent> ent, ref InteractHandEvent args)
    {
        if (!_heretic.TryGetHereticComponent(args.User, out var heretic, out _))
            return;

        if (heretic.RitualContainer.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("heretic-ritual-norituals"), args.User, args.User);
            return;
        }

        _uiSystem.OpenUi(ent.Owner, HereticRitualRuneUiKey.Key, args.User);
    }

    [SubscribeLocalEvent]
    private void OnRitualChosenMessage(Entity<HereticRitualRuneComponent> ent, ref HereticRitualMessage args)
    {
        var user = args.Actor;

        if (!_heretic.TryGetHereticComponent(user, out var heretic, out var mind))
            return;

        var ritual = GetEntity(args.Ritual);

        if (!heretic.RitualContainer.Contains(ritual))
            return;

        heretic.ChosenRitual = ritual;
        Dirty(mind, heretic);

        var ritualName = Name(ritual);
        _popup.PopupEntity(Loc.GetString("heretic-ritual-switch", ("name", ritualName)), user, user);
    }

    [SubscribeLocalEvent]
    private void OnInteractUsing(Entity<HereticRitualRuneComponent> ent, ref InteractUsingEvent args)
    {
        if (!_heretic.TryGetHereticComponent(args.User, out var heretic, out var mind))
            return;

        if (!HasComp<MansusGraspComponent>(args.Used))
            return;

        if (!_ritualQuery.TryComp(heretic.ChosenRitual, out var ritual))
        {
            _popup.PopupEntity(Loc.GetString("heretic-ritual-noritual"), args.User, args.User);
            return;
        }

        var raiser = EnsureComp<HereticRitualRaiserComponent>(heretic.ChosenRitual.Value);

        Entity<HereticRitualRaiserComponent, HereticRitualComponent> ritEnt = (heretic.ChosenRitual.Value, raiser,
            ritual);

        SetupBlackboard(ritEnt, args.User, mind, ent);

        if (TryDoRitual(ritEnt, args.User))
        {
            if (ritual.SuccessEffects)
            {
                ritual.InvokeAmount++;
                RitualSuccess(ent, args.User, true);
            }
        }
        else if (TryGetValue(ritEnt, CancelString, out string? cancelStr))
            _popup.PopupEntity(cancelStr, ent, args.User);

        raiser.Blackboard.Clear();
        Dirty(ritEnt);
    }

    [SubscribeLocalEvent]
    private void OnExamine(Entity<HereticRitualRuneComponent> ent, ref ExaminedEvent args)
    {
        if (!_heretic.TryGetHereticComponent(args.Examiner, out var h, out _))
            return;

        var name = h.ChosenRitual != null ? Name(h.ChosenRitual.Value) : Loc.GetString("heretic-ritual-none");
        args.PushMarkup(Loc.GetString("heretic-ritualrune-examine", ("rit", name)));
    }

    public void RitualSuccess(EntityUid ent, EntityUid user, bool predicted)
    {
        var coords = Transform(ent).Coordinates;
        if (predicted)
            _audio.PlayPredicted(RitualSuccessSound, coords, user);
        else
            _audio.PlayPvs(RitualSuccessSound, coords);

        var popup = Loc.GetString("heretic-ritual-success");
        _popup.PopupEntity(popup, ent, user);
        PredictedSpawnAttachedTo("HereticRuneRitualAnimation", ent.ToCoordinates());
    }

    #endregion
}
