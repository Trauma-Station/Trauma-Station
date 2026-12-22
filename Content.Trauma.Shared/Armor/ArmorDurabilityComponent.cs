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
    [DataField(required: true)]
    public float MaxHealth;

    /// <summary>
    /// Most armor HP a single attack can remove.
    /// </summary>
    [DataField(required: true)]
    public float MaxDamagePerHit;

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
}
