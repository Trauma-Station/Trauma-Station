using Content.Trauma.Common.JobListings;
using Content.Trauma.Common.Spy;

namespace Content.Client.PDA;

public sealed partial class PdaBoundUserInterface
{
    private void SetupBui()
    {
        _menu!.PdaEntity = Owner;

        _menu.ShowJobListingsButton.OnPressed += _ =>
        {
            SendPredictedMessage(new PdaShowJobListingsMessage());
        };

        _menu.ShowSpyUplinkButton.OnPressed += _ =>
        {
            SendPredictedMessage(new PdaShowSpyUplinkMessage());
        };
    }
}
