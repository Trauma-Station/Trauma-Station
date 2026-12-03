// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Trauma.Shared.Heretic.Systems;
using Content.Trauma.Shared.Heretic.Systems.PathSpecific.Cosmos;

namespace Content.Trauma.Shared.Heretic.EntityEffects;

/// <summary>
/// Spawns cosmic field at target coordinates
/// User must be not null and heretic
/// </summary>
public sealed partial class SpawnCosmicField : EntityEffectBase<SpawnCosmicField>
{
    [DataField]
    public float Lifetime = 30f;
}

public sealed partial class SpawnCosmicFieldEffectSystem : EntityEffectSystem<TransformComponent, SpawnCosmicField>
{
    [Dependency] private SharedStarMarkSystem _starMark = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;

    protected override void Effect(Entity<TransformComponent> ent, ref EntityEffectEvent<SpawnCosmicField> args)
    {
        if (args.User is not { } user || !_heretic.TryGetHereticComponent(user, out var heretic, out _))
            return;

        _starMark.SpawnCosmicField(ent.Comp.Coordinates, heretic.PathStage, args.Effect.Lifetime);
    }
}
