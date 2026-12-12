// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Goobstation.Shared.Smites;

public abstract partial class ToggleableSmiteSystem<T> : EntitySystem where T : Component
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<T, ComponentStartup>(OnInit);
        SubscribeLocalEvent<T, ComponentShutdown>(OnShutdown);
    }

    private void OnInit(Entity<T> ent, ref ComponentStartup args)
    {
        Set(ent.Owner);
    }

    private void OnShutdown(Entity<T> ent, ref ComponentShutdown args)
    {
        if (args.LifeStage >= EntityLifeStage.Terminating)
            return;

        Set(ent.Owner);
    }

    public abstract void Set(EntityUid owner);
}
