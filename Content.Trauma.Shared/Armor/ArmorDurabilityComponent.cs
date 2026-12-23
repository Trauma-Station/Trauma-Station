// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage.Prototypes;

namespace Content.Trauma.Shared.Armor;

/// <summary>
/// Armor that wears down when hit and protects less as it wears down.
/// The wear itself is stored in <c>DurabilityComponent</c>.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ArmorDurabilityComponent : Component
{
    /// <summary>
    /// Armor HP when undamaged.
    /// </summary>
    [DataField]
    public float MaxHealth = 100f;

    /// <summary>
    /// Most armor HP a single attack can remove. Generally, this should be the max hp of the armor,
    /// but for stuff like carriers with multiple plates, you'd want it to not be able to be one shot, for example:
    /// if it has 4 plates, make the max hit 25% of the total hp.
    /// </summary>
    [DataField]
    public float MaxDamagePerHit = float.MaxValue;

    /// <summary>
    /// Protection is full at or above this fraction of HP.
    /// </summary>
    [DataField]
    public float FullProtectionThreshold = 0.75f;

    /// <summary>
    /// Armor HP lost per point of incoming damage. Unlisted damage types cause no wear.
    /// </summary>
    [DataField(required: true)]
    public Dictionary<ProtoId<DamageTypePrototype>, float> WearModifiers = new();

    /// <summary>
    /// Shape of the falloff below the threshold. 1 is linear, higher drops more sharply.
    /// </summary>
    [DataField]
    public float FalloffExponent = 1f;
}
