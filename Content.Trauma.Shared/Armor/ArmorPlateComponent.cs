// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage.Prototypes;

namespace Content.Trauma.Shared.Armor;

/// <summary>
/// A plate that protects the wearer while inside a plate carrier.
/// Its protection comes from <c>ArmorComponent</c> and its HP from <see cref="ArmorDurabilityComponent"/>.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ArmorPlateComponent : Component
{
    /// <summary>
    /// Stamina damage taken per point of damage the plate absorbs.
    /// </summary>
    [DataField]
    public float StaminaTransfer;

    /// <summary>
    /// Fraction of movement speed lost for each of these plates carried.
    /// </summary>
    [DataField]
    public float SpeedPenalty;

    /// <summary>
    /// Fraction of the absorbed damage that still reaches the wearer.
    /// </summary>
    [DataField]
    public float DamageTransfer;

    [DataField]
    public ProtoId<DamageTypePrototype> TransferType = "Blunt";
}

/// <summary>
/// Armor that uses the first unbroken plate in its storage.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ArmorPlateCarrierComponent : Component;
