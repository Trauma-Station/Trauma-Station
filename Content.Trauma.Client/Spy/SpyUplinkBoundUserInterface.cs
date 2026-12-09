// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Store;
using Content.Trauma.Common.Spy;
using Content.Trauma.Shared.Spy;
using Content.Trauma.Shared.Spy.Ui;
using JetBrains.Annotations;
using Robust.Client.Player;

namespace Content.Trauma.Client.Spy;

[UsedImplicitly]
public sealed partial class SpyUplinkBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private IPlayerManager _player = default!;

    [ViewVariables]
    private SpyUplinkMenu? _menu;
    private SpyUplinkSystem? _system;

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<SpyUplinkMenu>();
        _menu.OnCollect += SendMessage;

        _system = EntMan.System<SpyUplinkSystem>();

        Update();
    }

    public override void Update()
    {
        base.Update();

        if (_player.LocalEntity is not { } player || _menu is not { } menu || _system is not { } sys)
            return;

        if (!EntMan.TryGetComponent(Owner, out SpyUplinkComponent? uplink))
        {
            Close();
            return;
        }

        menu.UpdateRewards(uplink.AvailableRewards);

        if (sys.TryGetSpyRule(player) is not { } rule ||
            !EntMan.TryGetComponent(rule, out SpyRuleComponent? comp))
        {
            menu.UpdateRefreshTime(null);
            menu.UpdateBounties(null);
            return;
        }

        menu.UpdateRefreshTime(comp.NextRefresh);
        menu.UpdateBounties(comp.CurrentBounties);
    }

    private void SendMessage(string id, ProtoId<ListingPrototype> listing)
    {
        SendPredictedMessage(new SpyRewardSelectedMessage(id, listing));
    }
}
