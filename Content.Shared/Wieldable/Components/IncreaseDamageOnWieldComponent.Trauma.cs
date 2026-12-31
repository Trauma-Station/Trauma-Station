using Content.Shared.Damage;

namespace Content.Shared.Wieldable.Components;

public sealed partial class IncreaseDamageOnWieldComponent
{
    [DataField]
    [AutoNetworkedField]
    public DamageSpecifier? HeavyDamage;
}
