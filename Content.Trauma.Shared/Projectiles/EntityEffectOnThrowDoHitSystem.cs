// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;
using Content.Shared.Throwing;

namespace Content.Trauma.Shared.Projectiles;

public sealed partial class EntityEffectOnThrowDoHitSystem : EntitySystem
{
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private SharedEntityConditionsSystem _conditions = default!;

    [SubscribeLocalEvent]
    private void OnHit(Entity<EntityEffectOnThrowDoHitComponent> ent, ref ThrowDoHitEvent args)
    {
        var user = args.Component.Thrower;

        if (!_conditions.TryConditions(args.Target, ent.Comp.TargetConditions, user))
            return;

        if (ent.Comp.TargetEffects is { } targetEffects)
            _effects.ApplyEffects(args.Target, targetEffects, user: user);

        if (ent.Comp.Effects is { } effects)
            _effects.ApplyEffects(ent.Owner, effects, user: user);
    }
}
