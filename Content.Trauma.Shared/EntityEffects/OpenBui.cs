// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;

namespace Content.Trauma.Shared.EntityEffects;

/// <summary>
/// Opens BUI on event target, if user is not null
/// </summary>
public sealed partial class OpenBui : EntityEffectBase<OpenBui>
{
    [DataField(required: true)]
    public Enum Key;
}

public sealed partial class OpenBuiEffectSystem : EntityEffectSystem<UserInterfaceComponent, OpenBui>
{
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    protected override void Effect(Entity<UserInterfaceComponent> ent, ref EntityEffectEvent<OpenBui> args)
    {
        if (args.User is { } user)
            _ui.OpenUi(ent.AsNullable(), args.Effect.Key, user);
    }
}
