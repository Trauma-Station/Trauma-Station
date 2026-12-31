// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Chemistry.Reagent;
using Content.Shared.StatusEffect;
using Content.Shared.Whitelist;

namespace Content.Goobstation.Shared.Wraith.Collisions;

[RegisterComponent, NetworkedComponent]
public sealed partial class StatusEffectOnCollideGhostComponent : Component
{
    [DataField]
    public ProtoId<StatusEffectPrototype> StatusEffect = "Corporeal";

    [DataField]
    public string Component = "Corporeal";

    [DataField]
    public EntityWhitelist? Whitelist;

    [DataField]
    public TimeSpan Duration;

    [DataField]
    public bool Refresh = true;

    [ViewVariables]
    public string FixtureId = "statusEffectCollision";

    [DataField]
    public ProtoId<ReagentPrototype>? RequiredReagent;
}

/// <summary>
/// Raised on the entity that collided with the object
/// </summary>
[ByRefEvent]
public record struct StatusEffectOnCollideEvent(TimeSpan EffectTimespan);
