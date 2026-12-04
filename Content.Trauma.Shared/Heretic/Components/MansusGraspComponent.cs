// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;

namespace Content.Trauma.Shared.Heretic.Components;

[RegisterComponent, NetworkedComponent]
public sealed partial class MansusGraspComponent : Component
{
    [DataField]
    public ProtoId<EntityEffectPrototype> DefaultEffect = "MansusGraspEffect";

    [DataField]
    public EntityEffect[]? SpecialEffects;
}
