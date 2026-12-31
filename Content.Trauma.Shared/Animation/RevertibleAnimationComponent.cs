// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Chemistry.Reagent;
using Content.Shared.FixedPoint;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;

namespace Content.Trauma.Shared.Animation;

/// <summary>
/// Remembers what an object was before it was animated/possessed.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class RevertibleAnimationComponent : Component
{
    /// <summary>
    /// Damage taken while alive that turns it back into an object.
    /// </summary>
    [DataField]
    public float RevertDamage = 50f;

    /// <summary>
    /// Reagent that banishes the spirit on touch.
    /// </summary>
    [DataField]
    public ProtoId<ReagentPrototype> BanishReagent = "Holywater";

    /// <summary>
    /// How much of the reagent is needed in one splash.
    /// </summary>
    [DataField]
    public FixedPoint2 BanishAmount = 5;

    /// <summary>
    /// Component name to its original copy, or null if the object didn't have it.
    /// </summary>
    public Dictionary<string, IComponent?> Original = new();

    /// <summary>
    /// Damage the object already had when it was animated/possessed.
    /// </summary>
    public float StartingDamage;

    /// <summary>
    /// Whether it has been possessed, so it reverts once possession ends.
    /// </summary>
    public bool Possessed;

    /// <summary>
    /// Set by holy things to revert it on the next update.
    /// </summary>
    public bool Banished;

    /// <summary>
    /// Thing that animated this.
    /// </summary>
    public EntityUid? Caster;

    public bool Anchored;
    public bool CanCollide;
    public bool FixedRotation;
    public BodyType BodyType;
    public BodyStatus BodyStatus;
    public Dictionary<string, (int Mask, int Layer, bool Hard)> Fixtures = new();
}
