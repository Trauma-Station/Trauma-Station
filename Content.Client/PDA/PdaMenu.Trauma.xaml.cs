using Content.Client.Message;
using Content.Shared.PDA;
using Content.Trauma.Common.Spy;
using Robust.Client.Player;

namespace Content.Client.PDA;

public sealed partial class PdaMenu
{
    [Dependency] private IPlayerManager _player = null!;
    [Dependency] private IEntityManager _entMan = null!;

    public EntityUid? PdaEntity;

    private string _currentDate = Loc.GetString("comp-pda-ui-unknown");

    private void SetupPda()
    {
        CurrentDateButton.OnPressed += _ =>
        {
            _clipboard.SetText(_currentDate);
        };
    }

    private void StateUpdate(PdaUpdateState state)
    {
        _currentDate = state.PdaOwnerInfo.CurrentDate.ToString("dd MMMM yyyy");
        CurrentDateLabel.SetMarkup(Loc.GetString("comp-pda-ui-current-date", ("date", _currentDate)));

        ShowJobListingsButton.Visible = state.HasJobBoard;

        if (PdaEntity is not { } pda)
        {
            ShowSpyUplinkButton.Visible = false;
            return;
        }

        var ev = new SpyUplinkAccessAttemptEvent(_player.LocalSession);
        _entMan.EventBus.RaiseLocalEvent(pda, ref ev);
        ShowSpyUplinkButton.Visible = ev.CanAccess;
    }
}
