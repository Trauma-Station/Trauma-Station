// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Server.BloodWorm.Components;
using Content.Trauma.Server.Language;
using Content.Medical.Common.Damage;
using Content.Medical.Common.Targeting;
using Content.Shared.Traits.Assorted;
using Content.Shared.Tag;
using Content.Trauma.Common.Language;
using Content.Trauma.Shared.Language.Events;
using Content.Trauma.Shared.Knowledge.Systems;
using Content.Shared.Body.Systems;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Mind;
using Content.Server.NPC.Components;
using Content.Server.NPC.Systems;
using Content.Server.Stunnable;
using Content.Trauma.Shared.BloodWorm;
using Content.Trauma.Shared.BloodWorm.Components;
using Content.Trauma.Common.Language.Components;
using Content.Trauma.Shared.Silicon.Components;
using Content.Shared.Actions;
using Content.Shared.Body.Events;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.FixedPoint;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.NPC;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Content.Shared.Popups;
using Content.Shared.Rejuvenate;
using Content.Shared.Examine;
using Content.Shared.Ghost.Components;
using Content.Shared.Projectiles;
using Content.Shared.Roles;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Alert;
using Content.Shared.Damage.Components;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;
using System.Linq;
using Robust.Shared.Timing;

namespace Content.Trauma.Server.BloodWorm.Systems;

public sealed partial class BloodWormSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private BloodstreamSystem _bloodstream = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private SharedContainerSystem _container = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private MobThresholdSystem _mobThreshold = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private StunSystem _stun = default!;
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private SharedRoleSystem _roles = default!;
    [Dependency] private LanguageSystem _language = default!;
    [Dependency] private SharedKnowledgeSystem _knowledge = default!;
    [Dependency] private TagSystem _tags = default!;
    [Dependency] private NpcFactionSystem _npcFaction = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    private readonly List<EntityUid> _pendingCocoonHatches = new();
    private static readonly ProtoId<NpcFactionPrototype> BloodWormFaction = "BloodWorm";
    private static readonly ProtoId<TagPrototype> DoorBumpOpener = "DoorBumpOpener";
    private static readonly EntProtoId BloodWormLanguageKnowledge = "LanguageBloodWorm";
    private static readonly ProtoId<DamageTypePrototype> BluntDamage = "Blunt";
    private static readonly ProtoId<DamageTypePrototype> AsphyxiationDamage = "Asphyxiation";

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodWormComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<BloodWormComponent, DetermineEntityLanguagesEvent>(OnWormLanguages);
        SubscribeLocalEvent<BloodWormHostComponent, DetermineEntityLanguagesEvent>(OnHostLanguages);
        SubscribeLocalEvent<BloodWormComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<BloodWormComponent, MindAddedMessage>(OnWormMindAdded);
        SubscribeLocalEvent<BloodWormComponent, MobStateChangedEvent>(OnWormStateChanged);

        SubscribeLocalEvent<BloodWormHostComponent, ComponentShutdown>(OnHostShutdown);
        SubscribeLocalEvent<BloodWormHostComponent, DamageDealtEvent>(OnHostDamageDealt);
        SubscribeLocalEvent<BloodWormHostComponent, BleedModifierEvent>(OnHostBleedModifier);

        SubscribeLocalEvent<BloodWormComponent, BloodWormLeaveHostActionEvent>(OnLeaveActionFromWorm);


        SubscribeLocalEvent<BloodWormComponent, BloodWormInvadeDoAfterEvent>(OnInvadeDoAfter);
        SubscribeLocalEvent<BloodWormComponent, BloodWormLeaveHostDoAfterEvent>(OnLeaveDoAfter);
        SubscribeLocalEvent<BloodWormHostComponent, BloodWormLeaveHostDoAfterEvent>(OnHostLeaveDoAfter);
        SubscribeLocalEvent<BloodWormComponent, BloodWormLeechDoAfterEvent>(OnLeechDoAfter);
        SubscribeLocalEvent<BloodWormComponent, MeleeHitEvent>(OnWormMeleeHit);

        SubscribeLocalEvent<BloodWormComponent, ExaminedEvent>(OnWormExaminedTarget);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        _pendingCocoonHatches.Clear();

        var query = EntityQueryEnumerator<BloodWormComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_mobState.IsDead(uid))
                continue;

            var elapsed = _timing.CurTime - comp.LastUpdate;
            if (elapsed < TimeSpan.FromSeconds(1))
                continue;

            comp.LastUpdate = _timing.CurTime;
            var elapsedSeconds = (float) elapsed.TotalSeconds;
            if (comp.Stage == BloodWormStage.Cocoon)
            {
                comp.CocoonAccumulator += elapsedSeconds;
                UpdateHealthHud(comp, uid);
                if (comp.CocoonHatchPrototype != null && comp.CocoonAccumulator >= comp.CocoonHatchDelay)
                    _pendingCocoonHatches.Add(uid);

                continue;
            }

            comp.BloodResource = MathF.Min(comp.MaxBloodResource, comp.BloodResource + comp.RegenPerSecond * elapsedSeconds);
            UpdateHealthHud(comp, uid);

            if (comp.Host is not { } host || TerminatingOrDeleted(host))
                continue;

            if (!TryComp(host, out BloodstreamComponent? hostBloodstream))
            {
                LeaveHost(uid, comp, true);
                continue;
            }

            if (comp.LeaveHostReagents.Count > 0
                && _solution.TryGetSolution(host, hostBloodstream.BloodSolutionName,
                    out _, out var chemSol))
            {
                foreach (var reagent in comp.LeaveHostReagents)
                {
                    if (chemSol.GetTotalPrototypeQuantity(reagent) > 0)
                    {
                        _popup.PopupEntity(Loc.GetString("blood-worm-leave-host-reagent-pain"), host, host);
                        LeaveHost(uid, comp, true);
                        break;
                    }
                }
            }
        }

        foreach (var cocoonUid in _pendingCocoonHatches)
        {
            if (!TryComp(cocoonUid, out BloodWormComponent? cocoonComp))
                continue;

            if (_mobState.IsDead(cocoonUid) ||
                cocoonComp.Stage != BloodWormStage.Cocoon ||
                cocoonComp.CocoonHatchPrototype == null ||
                cocoonComp.CocoonAccumulator < cocoonComp.CocoonHatchDelay)
            {
                continue;
            }

            HatchCocoon(cocoonUid, cocoonComp);
        }
    }

    private void OnMapInit(EntityUid uid, BloodWormComponent comp, MapInitEvent args)
    {
        if (comp.Stage == BloodWormStage.Hatchling)
            _tags.RemoveTag(uid, DoorBumpOpener);

        UpdateHealthHud(comp, uid);
        comp.LastUpdate = _timing.CurTime;
        TryAddAction(uid, comp.LeechAction, ref comp.LeechActionEntity);
        TryAddAction(uid, comp.InvadeAction, ref comp.InvadeActionEntity);
        TryAddAction(uid, comp.SpitAction, ref comp.SpitActionEntity);
        TryAddAction(uid, comp.MatureAction, ref comp.MatureActionEntity);
    }

    private void OnShutdown(EntityUid uid, BloodWormComponent comp, ComponentShutdown args)
    {
        LeaveHost(uid, comp, false);
        RemoveAction(uid, comp.LeechActionEntity);
        RemoveAction(uid, comp.InvadeActionEntity);
        RemoveAction(uid, comp.SpitActionEntity);
        RemoveAction(uid, comp.MatureActionEntity);
    }

    private void OnWormStateChanged(EntityUid uid, BloodWormComponent comp, MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead && comp.Host != null)
            LeaveHost(uid, comp, true);
    }

    private void OnWormLanguages(Entity<BloodWormComponent> ent, ref DetermineEntityLanguagesEvent args)
    {
        args.SpokenLanguages.Add("BloodWorm");
        args.UnderstoodLanguages.Add("BloodWorm");
    }

    private void OnHostLanguages(Entity<BloodWormHostComponent> ent, ref DetermineEntityLanguagesEvent args)
    {
        args.SpokenLanguages.Add("BloodWorm");
        args.UnderstoodLanguages.Add("BloodWorm");
    }

    private void OnWormMindAdded(Entity<BloodWormComponent> ent, ref MindAddedMessage args)
    {
        _language.UpdateEntityLanguages(ent.Owner);

        if (!_roles.MindHasRole<BloodWormRoleComponent>(args.Mind))
            _roles.MindAddRole(args.Mind, "MindRoleBloodWorm", mind: args.Mind.Comp, silent: true);

        Entity<MindComponent?> mind = (args.Mind.Owner, args.Mind.Comp);

        if (!_mind.TryFindObjective(mind, "BloodWormGrowthObjective", out _))
            _mind.TryAddObjective(args.Mind.Owner, args.Mind.Comp, "BloodWormGrowthObjective");

        if (!_mind.TryFindObjective(mind, "BloodWormTeamEscapeObjective", out _))
            _mind.TryAddObjective(args.Mind.Owner, args.Mind.Comp, "BloodWormTeamEscapeObjective");

        if (!_mind.TryFindObjective(mind, "BloodWormReproductionObjective", out _))
            _mind.TryAddObjective(args.Mind.Owner, args.Mind.Comp, "BloodWormReproductionObjective");

        if (!_mind.TryFindObjective(mind, "BloodWormCommandHostEscapeObjective", out _))
            _mind.TryAddObjective(args.Mind.Owner, args.Mind.Comp, "BloodWormCommandHostEscapeObjective");
    }

    private void OnHostShutdown(EntityUid uid, BloodWormHostComponent hostComp, ComponentShutdown args)
    {
        if (!TryComp(hostComp.Worm, out BloodWormComponent? wormComp))
            return;

        wormComp.Host = null;
        RemCompDeferred<BloodWormInfectedComponent>(uid);
        _alerts.ClearAlert(uid, "BloodWormHealth");
        _alerts.ClearAlert(uid, "BloodWormBlood");
        RemCompDeferred<BloodWormResourceComponent>(uid);
    }

    private void OnHostDamageDealt(Entity<BloodWormHostComponent> ent, ref DamageDealtEvent args)
    {
        var uid = ent.Owner;
        var hostComp = ent.Comp;
        if (!TryComp(hostComp.Worm, out BloodWormComponent? wormComp))
            return;

        var transfer = new DamageSpecifier();

        if (args.ModifiedDamage.DamageDict.TryGetValue("Heat", out var heatDelta) && heatDelta > 0)
            transfer.DamageDict["Heat"] = heatDelta;

        if (TryComp(uid, out BloodstreamComponent? bloodstream))
        {
            foreach (var (type, amount) in bloodstream.BloodlossDamage.DamageDict)
            {
                if (amount <= 0 || !args.ModifiedDamage.DamageDict.TryGetValue(type, out var delta) || delta <= 0)
                    continue;

                transfer.DamageDict[type] = transfer.DamageDict.GetValueOrDefault(type, 0) + delta;
            }
        }

        if (transfer.Empty)
            return;

        _damageable.TryChangeDamage(hostComp.Worm, transfer, ignoreResistances: true, interruptsDoAfters: false);

        // Do not negate host damage here: hosted body should keep burn/bloodloss damage,
        // while the worm additionally suffers mirrored damage.
        UpdateHealthHud(wormComp, hostComp.Worm);
    }

    private void OnHostBleedModifier(EntityUid uid, BloodWormHostComponent hostComp, ref BleedModifierEvent args)
    {
        if (!TryComp(hostComp.Worm, out BloodWormComponent? wormComp))
            return;

        // Use per-stage prototype tuning (e.g. hatchling/juvenile/adult differences).
        args.BleedAmount *= wormComp.HostBleedDamageMultiplier;
    }

    private void OnWormMeleeHit(EntityUid uid, BloodWormComponent comp, MeleeHitEvent args)
    {
        if (!args.IsHit || comp.Host is not { } host)
            return;

        if (!args.HitEntities.Contains(host))
            return;

        args.HitEntities = args.HitEntities.Where(ent => ent != host).ToHashSet();
    }

    public bool CanStartLeech(EntityUid uid, EntityUid target)
    {
        if (!TryComp(uid, out BloodWormComponent? comp))
            return false;

        if (comp.Host != null)
        {
            PopupToWorm(uid, comp, "blood-worm-cannot-while-hosted");
            return false;
        }

        if (!TryComp(target, out BloodstreamComponent? bloodstream))
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-target-no-blood"), uid, uid);
            return false;
        }

        if (HasComp<BloodWormHostComponent>(target))
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-target-occupied"), uid, uid);
            return false;
        }

        if (HasComp<BloodWormComponent>(target))
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-target-is-worm"), uid, uid);
            return false;
        }

        if (!_solution.ResolveSolution(target, bloodstream.BloodSolutionName, ref bloodstream.BloodSolution, out var bloodSolution))
            return false;

        if ((float) bloodSolution.Volume <= 0f)
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-target-empty"), uid, uid);
            return false;
        }

        return true;
    }

    public void SetLeechDoAfter(EntityUid uid, DoAfterId? id)
    {
        if (TryComp(uid, out BloodWormComponent? comp))
            comp.LeechDoAfter = id;
    }

    public bool TryPrepareInvade(EntityUid uid, EntityUid target)
    {
        if (!TryComp(uid, out BloodWormComponent? comp))
            return false;

        CancelLeech(comp);

        if (comp.Host != null)
            return false;

        if (HasComp<BloodWormHostComponent>(target))
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-target-occupied"), uid, uid);
            return false;
        }
        return true;
    }

    private void OnInvadeDoAfter(EntityUid uid, BloodWormComponent comp, BloodWormInvadeDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled || args.Args.Target is not { } target)
            return;

        args.Handled = true;

        if (comp.Host != null || !Exists(target) || HasComp<BloodWormHostComponent>(target) ||
            HasComp<SiliconComponent>(target) || !HasComp<HumanoidProfileComponent>(target) ||
            !HasComp<BloodstreamComponent>(target) || !_mobState.IsDead(target))
            return;

        TryEnterHost((uid, comp), target);
    }

    private void OnLeaveActionFromWorm(EntityUid uid, BloodWormComponent comp, BloodWormLeaveHostActionEvent args)
    {
        if (args.Handled || comp.Host is not { } host)
            return;

        CancelLeech(comp);
        if (_mobState.IsDead(host))
        {
            LeaveHost(uid, comp, true);
            args.Handled = true;
            return;
        }

        StartLeaveDoAfter(uid, uid, host, args.Delay);
        args.Handled = true;
    }

    public bool CanLeaveHost(EntityUid host)
    {
        return TryComp<BloodWormHostComponent>(host, out var hostComp) &&
               TryComp<BloodWormComponent>(hostComp.Worm, out var wormComp) && wormComp.Host == host;
    }

    public void TryLeaveHost(EntityUid host)
    {
        if (!TryComp<BloodWormHostComponent>(host, out var hostComp) ||
            !TryComp<BloodWormComponent>(hostComp.Worm, out var wormComp) || wormComp.Host != host)
            return;

        LeaveHost(hostComp.Worm, wormComp, true);
    }

    private void StartLeaveDoAfter(EntityUid worm, EntityUid performer, EntityUid host, float delay)
    {
        var doAfter = new DoAfterArgs(EntityManager, performer, delay, new BloodWormLeaveHostDoAfterEvent(), worm, target: host)
        {
            BreakOnDamage = false,
            BreakOnMove = false,
            BreakOnWeightlessMove = false,
            RequireCanInteract = false,
            AttemptFrequency = AttemptFrequency.StartAndEnd
        };

        _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnLeaveDoAfter(EntityUid uid, BloodWormComponent comp, BloodWormLeaveHostDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        args.Handled = true;
        LeaveHost(uid, comp, true);
    }

    private void OnHostLeaveDoAfter(EntityUid uid, BloodWormHostComponent comp, BloodWormLeaveHostDoAfterEvent args)
    {
        if (args.Handled || args.Cancelled)
            return;

        args.Handled = true;
        TryLeaveHost(uid);
    }

    public bool TryPrepareHealing(Entity<BloodWormResourceComponent> entity, float cost)
    {
        if (!TryComp<BloodWormHostComponent>(entity, out var hostComp) ||
            !TryComp<BloodWormComponent>(hostComp.Worm, out var wormComp) || wormComp.Host != entity.Owner)
            return false;

        if (!TrySpendConsumedBlood((hostComp.Worm, wormComp), cost))
        {
            PopupToWorm(hostComp.Worm, wormComp, "blood-worm-out-of-blood");
            return false;
        }

        entity.Comp.ConsumedBlood = wormComp.ConsumedBlood;
        entity.Comp.BloodAmount = (int) MathF.Round(MathF.Max(wormComp.ConsumedBlood, 0f));
        Dirty(entity);
        return true;
    }

    public bool TryPrepareSpit(Entity<BloodWormResourceComponent> entity, float cost)
    {
        var worm = entity.Owner;
        if (TryComp<BloodWormHostComponent>(entity, out var hostComp))
            worm = hostComp.Worm;

        if (!TryComp<BloodWormComponent>(worm, out var comp))
            return false;

        if (worm == entity.Owner)
            CancelLeech(comp);

        if (!TrySpendConsumedBlood((worm, comp), cost))
        {
            PopupToWorm(worm, comp, "blood-worm-out-of-blood");
            return false;
        }

        entity.Comp.ConsumedBlood = comp.ConsumedBlood;
        entity.Comp.BloodAmount = (int) MathF.Round(MathF.Max(comp.ConsumedBlood, 0f));
        Dirty(entity);
        return true;
    }

    public bool TryPrepareMature(Entity<BloodWormResourceComponent> entity)
    {
        if (!TryComp<BloodWormComponent>(entity, out var comp))
            return false;

        CancelLeech(comp);
        if (comp.Host != null)
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-cannot-mature-in-host"), entity, entity);
            return false;
        }

        if (!CanMature((entity, comp), notify: true) || !TryGetCocoonPrototype(comp.Stage, out _))
            return false;

        comp.ConsumedBlood = MathF.Max(0f, comp.ConsumedBlood - GetMatureCost(comp));
        return true;
    }

    public void FinishMature(EntityUid uid)
    {
        if (TryComp<BloodWormComponent>(uid, out var comp) && TryGetCocoonPrototype(comp.Stage, out var cocoon))
            TransformWorm(uid, comp, cocoon, grantBloodBonus: false);
    }

    public bool TryEnterHost(Entity<BloodWormComponent?> entity, EntityUid host)
    {
        if (!Resolve(entity, ref entity.Comp) || !Exists(host) || entity.Comp.Host != null ||
            HasComp<BloodWormHostComponent>(host) || HasComp<SiliconComponent>(host) ||
            !HasComp<HumanoidProfileComponent>(host) || !HasComp<BloodstreamComponent>(host) || !_mobState.IsDead(host))
            return false;

        var worm = entity.Owner;
        var comp = entity.Comp;

        var container = _container.EnsureContainer<Container>(host, comp.HostContainerId);
        if (!_container.Insert(worm, container))
            return false;

        var hostComp = EnsureComp<BloodWormHostComponent>(host);
        hostComp.Worm = worm;
        hostComp.OriginalMind = null;
        hostComp.HadBloodWormFaction = false;
        hostComp.WormNpcWasAwake = HasComp<ActiveNPCComponent>(worm);
        EnsureComp<BloodWormInfectedComponent>(host);

        TryAddHostAction(host, comp.LeaveHostAction, ref hostComp.LeaveActionEntity);
        TryAddHostAction(host, comp.InjectAction, ref hostComp.InjectActionEntity);
        TryAddHostAction(host, comp.ReviveHostAction, ref hostComp.ReviveActionEntity);
        TryAddHostAction(host, comp.SpitAction, ref hostComp.SpitActionEntity);

        if (_mind.TryGetMind(host, out var hostMindId, out _))
            hostComp.OriginalMind = hostMindId;

        if (TryComp(host, out NpcFactionMemberComponent? hostFaction))
            hostComp.HadBloodWormFaction = _npcFaction.IsMember((host, hostFaction), BloodWormFaction);

        _npcFaction.AddFaction((host, CompOrNull<NpcFactionMemberComponent>(host)), BloodWormFaction);

        if (_knowledge.GetContainer(host) is { } brain && _knowledge.GetKnowledge(brain, BloodWormLanguageKnowledge) == null)
            hostComp.GrantedLanguageKnowledge = _knowledge.EnsureKnowledge(brain, BloodWormLanguageKnowledge, 100, popup: false) != null;

        _language.UpdateEntityLanguages(host);

        if (_mind.TryGetMind(worm, out var wormMindId, out var wormMind))
        {
            hostComp.WormMind = wormMindId;
            hostComp.WormMindPreventGhosting = wormMind.PreventGhosting;
            wormMind.PreventGhosting = true;
            _mind.TransferTo(wormMindId, host);
        }

        // Worm should not keep NPC aggro logic while hidden in a host.
        _npc.SleepNPC(worm);

        comp.Host = host;
        UpdateHealthHud(comp, worm);

        if (TryComp(host, out BloodstreamComponent? bloodstream) &&
            _solution.ResolveSolution(host, bloodstream.BloodSolutionName, ref bloodstream.BloodSolution, out var blood))
        {
            hostComp.CachedBloodVolume = (float) blood.Volume;
            var missing = (float) (blood.MaxVolume - blood.Volume);
            if (missing > 0)
                _bloodstream.TryModifyBloodLevel((host, bloodstream), FixedPoint2.New(missing));
        }

        _audio.PlayPvs(comp.EnterHostSound, host);
        _popup.PopupEntity(Loc.GetString("blood-worm-enter-host", ("target", Identity.Entity(host, EntityManager))), host, host);
        return true;
    }

    private void LeaveHost(EntityUid worm, BloodWormComponent comp, bool transferMindToWorm)
    {
        if (comp.Host is not { } host || !Exists(host))
            return;

        if (transferMindToWorm && _mind.TryGetMind(host, out var hostMindId, out _))
            _mind.TransferTo(hostMindId, worm);

        if (TryComp(host, out BloodWormHostComponent? hostComp))
        {
            RemoveAction(host, hostComp.LeaveActionEntity);
            RemoveAction(host, hostComp.InjectActionEntity);
            RemoveAction(host, hostComp.ReviveActionEntity);
            RemoveAction(host, hostComp.SpitActionEntity);
            if (TryComp(host, out BloodstreamComponent? hostBloodstream))
            {
                var currentBlood = GetCurrentBlood((host, hostBloodstream));
                var bloodDelta = hostComp.CachedBloodVolume - currentBlood;
                if (MathF.Abs(bloodDelta) > 0.01f)
                    _bloodstream.TryModifyBloodLevel((host, hostBloodstream), FixedPoint2.New(bloodDelta));
            }

            if (hostComp.OriginalMind is { } originalMind &&
                TryComp(originalMind, out MindComponent? originalMindComp) &&
                originalMindComp.OwnedEntity != host)
            {
                var owned = originalMindComp.OwnedEntity;
                var canReturnToHost = owned == null || HasComp<GhostComponent>(owned.Value);
                if (canReturnToHost)
                    _mind.TransferTo(originalMind, host, ghostCheckOverride: true, createGhost: false, mind: originalMindComp);
            }

            if (!hostComp.HadBloodWormFaction)
                _npcFaction.RemoveFaction((host, CompOrNull<NpcFactionMemberComponent>(host)), BloodWormFaction);

            if (hostComp.WormMind is { } wormMindId &&
                TryComp(wormMindId, out MindComponent? wormMind))
            {
                wormMind.PreventGhosting = hostComp.WormMindPreventGhosting;
            }

            if (hostComp.WormNpcWasAwake && !TerminatingOrDeleted(worm) && !HasComp<ActorComponent>(worm))
                _npc.WakeNPC(worm);

            RemComp<BloodWormHostComponent>(host);
            if (hostComp.GrantedLanguageKnowledge)
                _knowledge.RemoveKnowledge(host, BloodWormLanguageKnowledge);
            _language.UpdateEntityLanguages(host);
        }

        if (!TerminatingOrDeleted(worm))
        {
            var container = _container.EnsureContainer<Container>(host, comp.HostContainerId);
            _container.Remove(worm, container);
            _transform.SetCoordinates(worm, Transform(host).Coordinates);
        }

        _audio.PlayPvs(comp.LeaveHostSound, host);
        _popup.PopupEntity(Loc.GetString("blood-worm-leave-host"), host, host);
        _mobState.ChangeMobState(host, MobState.Dead);
        comp.Host = null;
        if (!TerminatingOrDeleted(worm))
            UpdateHealthHud(comp, worm);
        RemCompDeferred<BloodWormInfectedComponent>(host);
        _alerts.ClearAlert(host, "BloodWormHealth");
        _alerts.ClearAlert(host, "BloodWormBlood");
        RemCompDeferred<BloodWormResourceComponent>(host);
    }

    private EntityUid TransformWorm(EntityUid oldWorm, BloodWormComponent oldComp, EntProtoId newProto, bool grantBloodBonus = true)
    {
        var coords = Transform(oldWorm).Coordinates;
        var newWorm = Spawn(newProto, coords);

        if (!TryComp(newWorm, out BloodWormComponent? newComp))
            return newWorm;

        newComp.ConsumedBlood = oldComp.ConsumedBlood;
        newComp.SyntheticBloodConsumed = oldComp.SyntheticBloodConsumed;
        var bonus = grantBloodBonus ? 25f : 0f;
        newComp.BloodResource = MathF.Min(newComp.MaxBloodResource, oldComp.BloodResource + bonus);
        UpdateHealthHud(newComp, newWorm);

        if (_mind.TryGetMind(oldWorm, out var oldMindId, out _))
            _mind.TransferTo(oldMindId, newWorm);

        QueueDel(oldWorm);
        return newWorm;
    }

    private bool TryGetCocoonPrototype(BloodWormStage stage, out EntProtoId proto)
    {
        switch (stage)
        {
            case BloodWormStage.Hatchling:
                proto = "MobBloodWormCocoonJuvenile";
                return true;
            case BloodWormStage.Juvenile:
                proto = "MobBloodWormCocoonAdult";
                return true;
            case BloodWormStage.Adult:
                proto = "MobBloodWormCocoonReproduction";
                return true;
            default:
                proto = default;
                return false;
        }
    }

    private void HatchCocoon(EntityUid uid, BloodWormComponent comp)
    {
        if (comp.CocoonHatchPrototype == null)
            return;

        _audio.PlayPvs(comp.CocoonHatchSound, uid);

        // QueueDel is deferred; clear hatch data first to prevent duplicate hatches.
        var hatchProto = comp.CocoonHatchPrototype.Value;
        comp.CocoonHatchPrototype = null;

        var coords = Transform(uid).Coordinates;
        for (var i = 0; i < comp.CocoonSpawnHatchlings; i++)
        {
            var hatchling = Spawn("MobBloodWormHatchling", coords);
            var ghostRole = EnsureComp<GhostRoleComponent>(hatchling);
            ghostRole.RoleName = "ghost-role-information-blood-worm-name";
            ghostRole.RoleDescription = "ghost-role-information-blood-worm-description";
            ghostRole.RoleRules = "ghost-role-information-rules-team-antagonist";
            ghostRole.MindRoles.Clear();
            ghostRole.MindRoles.Add("MindRoleBloodWorm");
            EnsureComp<GhostTakeoverAvailableComponent>(hatchling);
        }

        var newWorm = TransformWorm(uid, comp, hatchProto);
        if (comp.CocoonResetProgress && TryComp(newWorm, out BloodWormComponent? newComp))
        {
            newComp.ConsumedBlood = 0;
            newComp.SyntheticBloodConsumed = 0;
            UpdateHealthHud(newComp, newWorm);
        }
    }

    private bool CanMature(Entity<BloodWormComponent> worm, bool notify = false)
    {
        if (worm.Comp.Stage == BloodWormStage.Cocoon)
            return false;

        var required = GetMatureCost(worm.Comp);

        if (worm.Comp.Stage == BloodWormStage.Adult)
            return true;

        if (worm.Comp.ConsumedBlood >= required)
            return true;

        if (notify)
        {
            _popup.PopupEntity(
                Loc.GetString("blood-worm-not-ready", ("progress", MathF.Round(worm.Comp.ConsumedBlood)), ("required", MathF.Round(required))),
                worm.Owner,
                worm.Owner);
        }

        return false;
    }

    private float GetMatureCost(BloodWormComponent comp)
    {
        return comp.Stage switch
        {
            BloodWormStage.Hatchling => comp.HatchlingMatureThreshold,
            BloodWormStage.Juvenile => comp.JuvenileMatureThreshold,
            BloodWormStage.Adult => comp.ConsumedBlood,
            _ => 0f
        };
    }

    private void GainBlood(Entity<BloodWormComponent> worm, float amount, float syntheticFraction)
    {
        if (amount <= 0f)
            return;

        var synthFraction = Math.Clamp(syntheticFraction, 0f, 1f);
        var synthAmount = amount * synthFraction * worm.Comp.SyntheticEfficiency;
        var normalAmount = amount - amount * synthFraction;

        var remainingSynthetic = MathF.Max(0f, worm.Comp.MaxSyntheticBloodGain - worm.Comp.SyntheticBloodConsumed);
        var appliedSynth = MathF.Min(remainingSynthetic, synthAmount);

        worm.Comp.SyntheticBloodConsumed += appliedSynth;
        worm.Comp.ConsumedBlood += normalAmount + appliedSynth;
        worm.Comp.BloodResource = MathF.Min(worm.Comp.MaxBloodResource, worm.Comp.BloodResource + amount * 0.2f);
        UpdateHealthHud(worm.Comp, worm.Owner);
        AddLifetimeConsumedBlood(worm.Owner, worm.Comp, normalAmount + appliedSynth);
    }

    private void AddLifetimeConsumedBlood(EntityUid worm, BloodWormComponent comp, float amount)
    {
        if (amount <= 0f)
            return;

        var controlled = comp.Host ?? worm;
        if (!_mind.TryGetMind(controlled, out var mindId, out var mind))
            return;

        if (!_roles.MindHasRole<BloodWormRoleComponent>((mindId, mind), out var role))
            return;

        role.Value.Comp2.LifetimeConsumedBlood += amount;
    }

    private bool TrySpendBlood(Entity<BloodWormComponent> worm, float amount)
    {
        if (amount <= 0f)
            return true;

        if (worm.Comp.BloodResource < amount)
            return false;

        worm.Comp.BloodResource -= amount;
        return true;
    }

    private bool TrySpendConsumedBlood(Entity<BloodWormComponent> worm, float amount)
    {
        if (amount <= 0f)
            return true;

        if (worm.Comp.ConsumedBlood < amount)
            return false;

        worm.Comp.ConsumedBlood -= amount;
        return true;
    }

    private float GetCurrentBlood(Entity<BloodstreamComponent> bloodstream)
    {
        if (!_solution.ResolveSolution(bloodstream.Owner, bloodstream.Comp.BloodSolutionName, ref bloodstream.Comp.BloodSolution, out var blood))
            return 0f;

        return (float) blood.Volume;
    }

    private float DrainBloodNoSpill(Entity<BloodstreamComponent> bloodstream, float amount)
    {
        if (amount <= 0f ||
            !_solution.ResolveSolution(bloodstream.Owner, bloodstream.Comp.BloodSolutionName, ref bloodstream.Comp.BloodSolution, out var blood))
        {
            return 0f;
        }

        var toDrain = FixedPoint2.Min(FixedPoint2.New(amount), blood.Volume);
        if (toDrain <= 0)
            return 0f;

        if (bloodstream.Comp.BloodSolution is not { } solution)
            return 0f;

        var drained = _solution.SplitSolution(solution, toDrain);
        return (float) drained.Volume;
    }

    private void UpdateHealthHud(BloodWormComponent comp, EntityUid? worm = null)
    {
        var target = comp.Host ?? worm;
        if (target == null)
            return;

        var resource = EnsureComp<BloodWormResourceComponent>(target.Value);
        resource.BloodAmount = (int) MathF.Round(MathF.Max(comp.ConsumedBlood, 0f));
        resource.SpitBlood = comp.BloodResource;
        resource.ConsumedBlood = comp.ConsumedBlood;
        resource.MatureCost = GetMatureCost(comp);
        resource.CanMature = comp.Host == null && TryGetCocoonPrototype(comp.Stage, out _);
        resource.MatureSound = comp.CocoonFormSound;
        resource.SpitProjectile = comp.SpitProjectile;
        resource.SpitProjectileSpeed = comp.SpitProjectileSpeed;
        resource.SpitSound = comp.SpitSound;
        Dirty(target.Value, resource);
        _alerts.ShowAlert(target.Value, resource.BloodAlert);

        if (comp.Host != null && worm is { } wormUid &&
            _mobThreshold.TryGetThresholdForState(wormUid, MobState.Dead, out var threshold) && threshold > 0)
        {
            var damage = _damageable.GetTotalDamage(wormUid);
            var severity = (short) Math.Clamp((int) MathF.Floor(6 * (float) (damage / threshold.Value)), 0, 6);
            _alerts.ShowAlert(target.Value, "BloodWormHealth", severity);
        }
    }

    private void PopupToWorm(EntityUid worm, BloodWormComponent comp, string key)
    {
        var target = comp.Host ?? worm;
        _popup.PopupEntity(Loc.GetString(key), target, target);
    }

    private void CancelLeech(BloodWormComponent comp)
    {
        if (comp.LeechDoAfter == null)
            return;

        _doAfter.Cancel(comp.LeechDoAfter);
        comp.LeechDoAfter = null;
    }

    private void TryAddAction(EntityUid uid, EntProtoId? proto, ref EntityUid? actionEntity)
    {
        if (proto == null)
            return;

        _actions.AddAction(uid, ref actionEntity, proto, uid);
    }

    private void TryAddHostAction(EntityUid host, EntProtoId? proto, ref EntityUid? actionEntity)
    {
        if (proto == null)
            return;

        _actions.AddAction(host, ref actionEntity, proto, host);
    }

    private void RemoveAction(EntityUid uid, EntityUid? actionEntity)
    {
        if (actionEntity == null)
            return;

        _actions.RemoveAction(uid, actionEntity.Value);
    }

    private void DieWorm(EntityUid uid)
    {
        var damage = new DamageSpecifier(_proto.Index(BluntDamage), 1000f);
        _damageable.TryChangeDamage(uid, damage, ignoreResistances: true);
    }

    private void OnLeechDoAfter(EntityUid uid, BloodWormComponent comp, BloodWormLeechDoAfterEvent args)
    {
        if (args.Cancelled || args.Args.Target is not { } target || comp.Host != null)
        {
            args.Repeat = false;
            args.Handled = true;
            comp.LeechDoAfter = null;
            return;
        }

        if (!TryComp(target, out BloodstreamComponent? bloodstream) ||
            HasComp<BloodWormComponent>(target) ||
            HasComp<BloodWormHostComponent>(target) ||
            !_solution.ResolveSolution(target, bloodstream.BloodSolutionName, ref bloodstream.BloodSolution, out var blood))
        {
            args.Repeat = false;
            args.Handled = true;
            comp.LeechDoAfter = null;
            return;
        }

        var available = (float) blood.Volume;
        if (available <= 0f)
        {
            _popup.PopupEntity(Loc.GetString("blood-worm-target-empty"), uid, uid);
            args.Repeat = false;
            args.Handled = true;
            comp.LeechDoAfter = null;
            return;
        }

        var drainAmount = MathF.Min(available, args.DrainAmount);
        var synth = HasComp<HumanoidProfileComponent>(target) ? 0f : 1f;

        var drained = DrainBloodNoSpill((target, bloodstream), drainAmount);
        if (drained <= 0f)
        {
            args.Repeat = false;
            args.Handled = true;
            comp.LeechDoAfter = null;
            return;
        }

        GainBlood((uid, comp), drained, synth);
        _audio.PlayPvs(comp.LeechTickSound, uid);

        if (!_mobState.IsDead(target))
        {
            var damage = new DamageSpecifier(_proto.Index(AsphyxiationDamage), drained * 0.2f);
            _damageable.TryChangeDamage(target, damage);
            _stun.TryKnockdown(target, TimeSpan.FromSeconds(2), refresh: true, autoStand: true, drop: false, force: true);
            _stun.TryUpdateParalyzeDuration(target, TimeSpan.FromSeconds(2));
        }

        _popup.PopupEntity(Loc.GetString("blood-worm-leech-success", ("target", Identity.Entity(target, EntityManager))), uid, uid);
        args.Repeat = false;
        args.Handled = true;
        StartLeechDoAfter(uid, target, args.TickDelay, args.DrainAmount, args.TickDelay, comp);
    }

    private void StartLeechDoAfter(EntityUid worm, EntityUid target, float delay, float drainAmount, float tickDelay, BloodWormComponent comp)
    {
        var doAfter = new DoAfterArgs(EntityManager, worm, delay, new BloodWormLeechDoAfterEvent { DrainAmount = drainAmount, TickDelay = tickDelay }, worm, target: target)
        {
            // Prevent tiny physics drift from killing repeat ticks;
            // distance/can-interact checks still stop the leech when separated.
            BreakOnMove = false,
            BreakOnDamage = true,
            DistanceThreshold = 1.5f,
            RequireCanInteract = true,
            CancelDuplicate = false
        };

        _doAfter.TryStartDoAfter(doAfter, out comp.LeechDoAfter);
    }

    private void OnWormExaminedTarget(EntityUid uid, BloodWormComponent comp, ExaminedEvent args)
    {
        if (args.Examined == uid || !TryComp(args.Examined, out BloodstreamComponent? bloodstream))
            return;

        if (!_solution.ResolveSolution(args.Examined, bloodstream.BloodSolutionName, ref bloodstream.BloodSolution, out var blood))
            return;

        var volume = MathF.Round((float) blood.Volume);
        if (volume <= 0)
            return;

        var synth = HasComp<HumanoidProfileComponent>(args.Examined) ? 0f : 1f;
        var synthText = synth >= 1f ? Loc.GetString("blood-worm-synthetic-full") : Loc.GetString("blood-worm-synthetic-none");
        var potential = volume * (1f - synth) + volume * synth * comp.SyntheticEfficiency;

        args.PushMarkup(Loc.GetString(
            "blood-worm-examine-target",
            ("volume", volume),
            ("potential", MathF.Round(potential)),
            ("synthetic", synthText)));
    }
}
