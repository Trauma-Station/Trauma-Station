// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Trauma.Shared.BloodWorm.Components;
using Content.Shared.Alert.Components;

namespace Content.Trauma.Client.BloodWorm;

public sealed partial class BloodWormResourceAlertSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BloodWormResourceComponent, GetGenericAlertCounterAmountEvent>(OnGetCounterAmount);
    }

    private void OnGetCounterAmount(Entity<BloodWormResourceComponent> ent, ref GetGenericAlertCounterAmountEvent args)
    {
        if (args.Alert.ID != ent.Comp.BloodAlert)
            return;

        args.Amount = ent.Comp.BloodAmount;
    }
}
