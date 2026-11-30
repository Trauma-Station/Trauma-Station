// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;

namespace Content.Trauma.Shared.ComplexEffects;

[ByRefEvent]
public readonly record struct ComplexEffectEvent<T>(T Effect, Entity<ComplexEffectRaiserComponent> Raiser, EntityUid? User, bool Predicted)
    where T : EntityEffectBase<T>;

[ByRefEvent]
public record struct ComplexConditionEvent<T>(T Condition, Entity<ComplexEffectRaiserComponent> Raiser, EntityUid? User, bool Result = false)
    where T : EntityConditionBase<T>;

/// <summary>
/// Raised on complex effect raiser when it spawns an entity using SpawnComplexEffect, can block future spawning
/// </summary>
[ByRefEvent]
public record struct ComplexEffectSpawnedEvent(EntityUid Spawned, EntityUid? User, EntityUid Raiser, bool CanSpawnMore = true);
