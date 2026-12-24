// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.IntegrationTests.Fixtures;
using Content.Server.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Trauma.Server.BloodWorm.Systems;
using Content.Trauma.Shared.BloodWorm;
using Content.Trauma.Common.VentCrawling;
using Content.Trauma.Server.BloodWorm.Components;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Trauma.BloodWorm;

[TestFixture]
public sealed class BloodWormTests : GameTest
{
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
        await pair.Server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity(prototype, map.GridCoords);
            Assert.That(entities.GetComponent<BloodWormComponent>(worm).Stage, Is.EqualTo(stage));
            Assert.That(entities.HasComponent<VentCrawlerComponent>(worm), Is.EqualTo(canCrawl));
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

        await pair.Server.WaitAssertion(() =>
        {
            var worm = entities.SpawnEntity("MobBloodWormHatchling", map.GridCoords);
            var host = entities.SpawnEntity("MobHuman", map.GridCoords);
            var wormMind = minds.CreateMind(null);
            var hostMind = minds.CreateMind(null);
            minds.TransferTo(wormMind, worm);
            minds.TransferTo(hostMind, host);

            Assert.That(worms.TryEnterHost(worm, host), Is.False);
            mobs.ChangeMobState(host, MobState.Dead);
            Assert.That(worms.TryEnterHost(worm, host), Is.True);
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(entities.HasComponent<BloodWormHostComponent>(host), Is.True);

            var leave = new BloodWormLeaveHostActionEvent();
            entities.EventBus.RaiseLocalEvent(host, leave);
            Assert.That(leave.Handled, Is.True);
            Assert.That(wormMind.Comp.OwnedEntity, Is.EqualTo(worm));
            Assert.That(hostMind.Comp.OwnedEntity, Is.EqualTo(host));
            Assert.That(entities.HasComponent<BloodWormHostComponent>(host), Is.False);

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
