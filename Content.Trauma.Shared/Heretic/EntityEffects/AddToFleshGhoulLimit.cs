// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Mind;
using Content.Trauma.Shared.Heretic.Components.Ghoul;

namespace Content.Trauma.Shared.Heretic.EntityEffects;

/// <summary>
/// Adds entity to user's (flesh heretic's) ghoul limit
/// </summary>
public sealed partial class AddToFleshGhoulLimit : EntityEffectBase<AddToFleshGhoulLimit>
{
    [DataField]
    public float Multiplier = 1f;
}

public sealed partial class AddToFleshGhoulLimitEffectSystem : EntityEffectSystem<GhoulComponent, AddToFleshGhoulLimit>
{
    [Dependency] private SharedMindSystem _mind = default!;

    protected override void Effect(Entity<GhoulComponent> ent, ref EntityEffectEvent<AddToFleshGhoulLimit> args)
    {
        if (args.User is not { } user || !_mind.TryGetMind(user, out var mind, out _) ||
            !TryComp(mind, out FleshHereticMindComponent? fleshMind))
            return;

        fleshMind.Ghouls.Add(ent);
        Dirty(mind, fleshMind);
    }
}
