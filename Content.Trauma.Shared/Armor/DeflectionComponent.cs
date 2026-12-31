// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage.Prototypes;

namespace Content.Trauma.Shared.Armor;

/// <summary>
/// Lets armor or a shield deflect hits that it fully resists.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DeflectionComponent : Component
{
    [DataField]
    public float Chance = 0.25f;

    [DataField]
    public float AngleDegrees = 30f;

    [DataField]
    public float DamageKept = 0.5f;

    [DataField]
    public float ThrownSpeed = 6f;

    [DataField]
    public float ThrownDistance = 2f;

    /// <summary>
    /// Multiplies the chance for a shield that is held but not raised.
    /// </summary>
    [DataField]
    public float PassiveChanceModifier = 0.25f;

    /// <summary>
    /// Projectiles need one of these damage types to be deflected.
    /// </summary>
    [DataField]
    public List<ProtoId<DamageTypePrototype>> Types = new() { "Ballistic", "Piercing" };
}

/// <summary>
/// Weakens a thrown item that has glanced off something, until it lands.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class DeflectedComponent : Component
{
    [DataField, AutoNetworkedField]
    public float DamageKept = 1f;
}
