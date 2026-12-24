// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.BloodWorm.Components;
using Content.Shared.Antag;
using Content.Shared.StatusIcon;
using Content.Shared.StatusIcon.Components;
using Robust.Client.Player;
using Robust.Shared.Prototypes;

namespace Content.Trauma.Client.BloodWorm;

public sealed partial class BloodWormStatusIconSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _prototype = default!;
    [Dependency] private IPlayerManager _player = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BloodWormInfectedComponent, GetStatusIconsEvent>(OnGetStatusIcons);
    }

    private void OnGetStatusIcons(Entity<BloodWormInfectedComponent> ent, ref GetStatusIconsEvent args)
    {
        var viewer = _player.LocalEntity;
        if (viewer == null)
            return;

        if (!HasComp<ShowAntagIconsComponent>(viewer.Value) && !HasComp<BloodWormResourceComponent>(viewer.Value))
            return;

        args.StatusIcons.Add(_prototype.Index(ent.Comp.StatusIcon));
    }
}
