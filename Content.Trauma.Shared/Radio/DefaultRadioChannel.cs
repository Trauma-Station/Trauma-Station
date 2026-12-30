// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Radio;

namespace Content.Trauma.Shared.Radio;

[RegisterComponent]
public sealed partial class DefaultRadioChannelComponent : Component
{
    [DataField(required: true)]
    public ProtoId<RadioChannelPrototype> Channel;
}

public sealed partial class DefaultRadioChannelSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DefaultRadioChannelComponent, GetDefaultRadioChannelEvent>(OnGetDefault);
    }

    private static void OnGetDefault(EntityUid uid, DefaultRadioChannelComponent component, GetDefaultRadioChannelEvent args)
    {
        args.Channel = component.Channel;
    }
}
