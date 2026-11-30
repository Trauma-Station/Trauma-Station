namespace Content.Shared.EntityEffects.Effects.Atmos;

public sealed partial class Flammable
{
    /// <summary>
    /// How much fire protection is mitigated (e.g. atmos firesuit+helmet is 1.0) when adding firestacks
    /// </summary>
    [DataField]
    public float FireProtectionPenetration;

    /// <summary>
    /// If not null, first set target fire stacks to this value, if they were below it, then apply fire stacks normally
    /// </summary>
    [DataField]
    public float? MinFireStacks;
}
