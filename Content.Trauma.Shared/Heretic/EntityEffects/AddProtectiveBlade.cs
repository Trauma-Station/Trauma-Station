// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Trauma.Shared.Heretic.Systems.PathSpecific.Blade;

namespace Content.Trauma.Shared.Heretic.EntityEffects;

public sealed partial class AddProtectiveBlade : EntityEffectBase<AddProtectiveBlade>;

public sealed partial class AddProtectiveBladeEffectSystem : EntityEffectSystem<TransformComponent, AddProtectiveBlade>
{
    [Dependency] private ProtectiveBladeSystem _pblade = default!;

    protected override void Effect(Entity<TransformComponent> entity, ref EntityEffectEvent<AddProtectiveBlade> args)
    {
        _pblade.AddProtectiveBlade(entity, args.User);
    }
}
