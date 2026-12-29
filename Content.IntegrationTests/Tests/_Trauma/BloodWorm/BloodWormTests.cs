// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.IntegrationTests.Fixtures;
using System.Linq;
using Content.Server.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Tag;
using Content.Shared.DoAfter;
using Content.Shared.Actions;
using Content.Shared.Projectiles;
using Content.Shared.EntityTable;
using Content.Shared.EntityTable.EntitySelectors;
using Content.Trauma.Server.BloodWorm.Systems;
using Content.Trauma.Shared.BloodWorm;
using Content.Trauma.Shared.BloodWorm.Components;
using Content.Trauma.Common.VentCrawling;
using Content.Trauma.Server.BloodWorm.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using Content.Trauma.Server.Language;

namespace Content.IntegrationTests.Tests._Trauma.BloodWorm;

[TestFixture]
public sealed class BloodWormTests : GameTest
{
    private static readonly ProtoId<TagPrototype> DoorBumpOpener = "DoorBumpOpener";
    private static readonly ProtoId<EntityTablePrototype> BasicAntagEvents = "BasicAntagEventsTrauma";

    [Test]
    public async Task BloodWormEventIsAddedToExistingEventPool()
    {
        var prototypes = Pair.Server.ResolveDependency<IPrototypeManager>();
        await Server.WaitAssertion(() =>
        {
            var table = prototypes.Index(BasicAntagEvents);
            Assert.That(table.Table, Is.TypeOf<AllSelector>());
            var ids = ((AllSelector) table.Table).Children.OfType<EntSelector>().Select(selector => selector.Id.Id).ToArray();
            Assert.That(ids.Count(id => id == "BloodWormSpawn"), Is.EqualTo(1));
            Assert.That(ids, Does.Contain("SingulothKnightsMidround"));
            Assert.That(ids, Does.Contain("MorphMidroundRule"));
        });
    }

    [Test]
    public async Task OnlyBloodWormSpeechBypassesSpeakerMastery()
    {
        var map = await Pair.CreateTestMap();
        var entities = Pair.Server.ResolveDependency<IEntityManager>();
        var languages = entities.System<LanguageSystem>();
        await Server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            var bloodWorm = languages.GetLanguagePrototype("BloodWorm")!;
            var common = languages.GetLanguagePrototype("TauCetiBasic")!;
            Assert.That(languages.ObfuscateSpeech("hello", bloodWorm, worm), Is.Not.EqualTo("hello"));
            Assert.That(languages.ObfuscateSpeech("hello", common, worm), Is.EqualTo("hello"));
            entities.DeleteEntity(worm);
        });
    }

    [Test]
    public async Task DeletingHostedWormDoesNotWakeDeletedNpc()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var worm = SEntMan.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            var host = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            SEntMan.System<MobStateSystem>().ChangeMobState(host, MobState.Dead);
            Assert.That(SEntMan.System<BloodWormSystem>().TryEnterHost(worm, host), Is.True);
            SEntMan.DeleteEntity(worm);
            Assert.That(SEntMan.HasComponent<BloodWormHostComponent>(host), Is.False);
        });
    }

    [Test]
    public async Task SpitConsumesBloodAndCreatesProjectile()
    {
        var map = await Pair.CreateTestMap();
        await Server.WaitAssertion(() =>
        {
            var worm = SEntMan.SpawnEntity("MobBloodWormJuvenile", map.GridCoords);
            var blood = SEntMan.GetComponent<BloodWormComponent>(worm);
            blood.ConsumedBlood = 10f;
            var before = blood.ConsumedBlood;
            var spit = new BloodWormSpitActionEvent { Target = map.GridCoords, BloodCost = 6f };
            SEntMan.EventBus.RaiseLocalEvent(worm, spit);
            Assert.That(spit.Handled, Is.True);
            Assert.That(blood.ConsumedBlood, Is.EqualTo(before - 6f));
            var failedSpit = new BloodWormSpitActionEvent { Target = map.GridCoords, BloodCost = 6f };
            SEntMan.EventBus.RaiseLocalEvent(worm, failedSpit);
            Assert.That(failedSpit.Handled, Is.False);
            Assert.That(blood.ConsumedBlood, Is.EqualTo(4f));
            var query = SEntMan.EntityQueryEnumerator<ProjectileComponent>();
            Assert.That(query.MoveNext(out _), Is.True);
        });
    }

    [Test]
    public async Task SpitConsumesBloodOnClient()
    {
        var map = await Pair.CreateTestMap();
        EntityUid worm = default;
        await Server.WaitAssertion(() =>
        {
            worm = SEntMan.SpawnEntity("MobBloodWormJuvenile", map.GridCoords);
            SEntMan.GetComponent<BloodWormComponent>(worm).ConsumedBlood = 10f;
            Server.PlayerMan.SetAttachedEntity(ServerSession!, worm);
        });
        await Pair.RunTicksSync(5);

        var clientWorm = Pair.ToClientUid(worm);
        await Client.WaitAssertion(() =>
        {
            var resource = CEntMan.GetComponent<BloodWormResourceComponent>(clientWorm);
            var before = resource.ConsumedBlood;
            var position = CEntMan.GetComponent<TransformComponent>(clientWorm).Coordinates;
            var spit = new BloodWormSpitActionEvent { Target = position, BloodCost = 6f };
            CEntMan.EventBus.RaiseLocalEvent(clientWorm, spit);
            Assert.That(spit.Handled, Is.True);
            Assert.That(resource.ConsumedBlood, Is.EqualTo(before - 6f));
            Assert.That(resource.BloodAmount, Is.EqualTo(4));
            var query = CEntMan.EntityQueryEnumerator<ProjectileComponent>();
            Assert.That(query.MoveNext(out _), Is.True);
        });
    }

    [Test]
    public async Task MatureConsumesBloodOnClient()
    {
        var map = await Pair.CreateTestMap();
        EntityUid worm = default;
        await Server.WaitAssertion(() =>
        {
            worm = SEntMan.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            SEntMan.GetComponent<BloodWormComponent>(worm).ConsumedBlood = 500;
            Server.PlayerMan.SetAttachedEntity(ServerSession!, worm);
        });
        await Pair.RunTicksSync(40);

        var clientWorm = Pair.ToClientUid(worm);
        await Client.WaitAssertion(() =>
        {
            var resource = CEntMan.GetComponent<BloodWormResourceComponent>(clientWorm);
            var mature = new BloodWormMatureActionEvent();
            CEntMan.EventBus.RaiseLocalEvent(clientWorm, mature);
            Assert.That(mature.Handled, Is.True);
            Assert.That(resource.ConsumedBlood, Is.Zero);
        });
    }

    [Test]
    public async Task LeavingLivingHostStartsOnClient()
    {
        var map = await Pair.CreateTestMap();
        EntityUid host = default;
        await Server.WaitAssertion(() =>
        {
            var worm = SEntMan.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            SEntMan.GetComponent<BloodWormComponent>(worm).ConsumedBlood = 100;
            host = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            var mobs = SEntMan.System<MobStateSystem>();
            mobs.ChangeMobState(host, MobState.Dead);
            Assert.That(SEntMan.System<BloodWormSystem>().TryEnterHost(worm, host), Is.True);
            mobs.ChangeMobState(host, MobState.Alive);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, host);
        });
        await Pair.RunTicksSync(5);

        var clientHost = Pair.ToClientUid(host);
        await Client.WaitAssertion(() =>
        {
            var resource = CEntMan.GetComponent<BloodWormResourceComponent>(clientHost);
            var heal = new BloodWormInjectActionEvent { BloodCost = 65f, HealAmount = 65f };
            CEntMan.EventBus.RaiseLocalEvent(clientHost, heal);
            Assert.That(heal.Handled, Is.True);
            Assert.That(resource.ConsumedBlood, Is.EqualTo(35f));

            var revive = new BloodWormReviveHostActionEvent();
            CEntMan.EventBus.RaiseLocalEvent(clientHost, revive);
            Assert.That(revive.Handled, Is.True);

            var action = new BloodWormLeaveHostActionEvent();
            CEntMan.EventBus.RaiseLocalEvent(clientHost, action);
            Assert.That(action.Handled, Is.True);
            var doAfters = CEntMan.GetComponent<DoAfterComponent>(clientHost).DoAfters;
            Assert.That(doAfters.Values.Any(after => after.Args.Event is BloodWormLeaveHostDoAfterEvent), Is.True);
        });

        await Server.WaitAssertion(() =>
        {
            var action = new BloodWormLeaveHostActionEvent();
            SEntMan.EventBus.RaiseLocalEvent(host, action);
            Assert.That(action.Handled, Is.True);
        });
        await Pair.RunTicksSync(120);
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.HasComponent<BloodWormHostComponent>(host), Is.False));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task TargetedActionStartsOnClientBeforeServerConfirmation(bool leech)
    {
        var map = await Pair.CreateTestMap();
        EntityUid worm = default;
        EntityUid host = default;
        await Server.WaitAssertion(() =>
        {
            worm = SEntMan.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            host = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            SEntMan.System<MobStateSystem>().ChangeMobState(host, MobState.Dead);
            Server.PlayerMan.SetAttachedEntity(ServerSession!, worm);
        });
        await Pair.RunTicksSync(5);

        var clientWorm = Pair.ToClientUid(worm);
        var clientHost = Pair.ToClientUid(host);
        await Client.WaitAssertion(() =>
        {
            EntityTargetActionEvent action = leech
                ? new BloodWormLeechActionEvent { Target = clientHost }
                : new BloodWormInvadeActionEvent { Target = clientHost };
            CEntMan.EventBus.RaiseLocalEvent(clientWorm, (object) action);
            Assert.That(action.Handled, Is.True);
            var doAfters = CEntMan.GetComponent<DoAfterComponent>(clientWorm).DoAfters;
            Assert.That(doAfters.Values.Any(after => leech
                ? after.Args.Event is BloodWormLeechDoAfterEvent
                : after.Args.Event is BloodWormInvadeDoAfterEvent), Is.True);
        });
    }

    [Test]
    [TestCase("MobBloodWormHatchling", BloodWormStage.Hatchling, true)]
    [TestCase("MobBloodWormJuvenile", BloodWormStage.Juvenile, false)]
    [TestCase("MobBloodWormAdult", BloodWormStage.Adult, false)]
    [TestCase("MobBloodWormCocoonJuvenile", BloodWormStage.Cocoon, false)]
    public async Task StagesSpawnWithExpectedAbilities(string prototype, BloodWormStage stage, bool canCrawl)
    {
        var pair = Pair;
        var map = await pair.CreateTestMap();
        var entities = pair.Server.ResolveDependency<IEntityManager>();
        var tags = entities.System<TagSystem>();
        await pair.Server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity(prototype, map.GridCoords);
            Assert.That(entities.GetComponent<BloodWormComponent>(worm).Stage, Is.EqualTo(stage));
            Assert.That(entities.HasComponent<VentCrawlerComponent>(worm), Is.EqualTo(canCrawl));
            if (stage is BloodWormStage.Hatchling or BloodWormStage.Juvenile or BloodWormStage.Adult)
                Assert.That(tags.HasTag(worm, DoorBumpOpener), Is.EqualTo(stage != BloodWormStage.Hatchling));
            entities.DeleteEntity(worm);
        });
    }

    [Test]
    public async Task InvadingAndLeavingRestoresBothMinds()
    {
        var pair = Pair;
        var map = await pair.CreateTestMap();
        var entities = pair.Server.ResolveDependency<IEntityManager>();
        var worms = entities.System<BloodWormSystem>();
        var mobs = entities.System<MobStateSystem>();
        var minds = entities.System<MindSystem>();
        var languages = entities.System<LanguageSystem>();

        await pair.Server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var wormMind = minds.CreateMind(null);
            var hostMind = minds.CreateMind(null);
            minds.TransferTo(wormMind, worm);
            minds.TransferTo(hostMind, host);
            Assert.That(languages.CanSpeak(worm, "BloodWorm"), Is.True);
            Assert.That(languages.CanUnderstand(worm, "BloodWorm"), Is.True);
            Assert.That(languages.CanUnderstand(host, "BloodWorm"), Is.False);
            var language = languages.GetLanguagePrototype("BloodWorm")!;
            Assert.That(languages.ObfuscateSpeech("hello", language), Is.Not.EqualTo("hello"));

            Assert.That(worms.TryEnterHost(worm, host), Is.False);
            mobs.ChangeMobState(host, MobState.Dead);
            Assert.That(worms.TryEnterHost(worm, host), Is.True);
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(entities.HasComponent<BloodWormHostComponent>(host), Is.True);
            Assert.That(languages.CanSpeak(host, "BloodWorm"), Is.True);
            Assert.That(languages.CanUnderstand(host, "BloodWorm"), Is.True);

            var leave = new BloodWormLeaveHostActionEvent();
            entities.EventBus.RaiseLocalEvent(host, leave);
            Assert.That(leave.Handled, Is.True);
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(worm));
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(entities.HasComponent<BloodWormHostComponent>(host), Is.False);
            Assert.That(languages.CanUnderstand(host, "BloodWorm"), Is.False);

            entities.DeleteEntity(worm);
            entities.DeleteEntity(host);
        });
    }


    [Test]
    public async Task HatchlingNeedsBloodToFormCocoon()
    {
        var pair = Pair;
        var map = await pair.CreateTestMap();
        var entities = pair.Server.ResolveDependency<IEntityManager>();
        await pair.Server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            var component = entities.GetComponent<BloodWormComponent>(worm);
            component.ConsumedBlood = 499;
            var tooEarly = new BloodWormMatureActionEvent();
            entities.EventBus.RaiseLocalEvent(worm, tooEarly);
            Assert.That(tooEarly.Handled, Is.False);

            component.ConsumedBlood = 500;
            var mature = new BloodWormMatureActionEvent();
            entities.EventBus.RaiseLocalEvent(worm, mature);
            Assert.That(mature.Handled, Is.True);
            var foundCocoon = false;
            var query = entities.EntityQueryEnumerator<BloodWormComponent>();
            while (query.MoveNext(out var candidate))
                foundCocoon |= candidate.Stage == BloodWormStage.Cocoon;
            Assert.That(foundCocoon, Is.True);
        });
    }

}
