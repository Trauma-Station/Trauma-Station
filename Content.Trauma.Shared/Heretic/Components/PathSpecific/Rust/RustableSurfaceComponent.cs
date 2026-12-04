// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Heretic.Components.PathSpecific.Rust;

/// <summary>
/// Walls with this component can be rusted by rust heretic
/// If wall also has <see cref="RustedWallComponent"/> - it will be deleted upon rusting
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class RustableSurfaceComponent : Component
{
    /// <summary>
    /// If rust heretic passive ability level is less than this - they won't be able to rust this surface
    /// If it is greater than 3, this becomes non rustable, since max passive level is 3
    /// </summary>
    [DataField]
    public int MinPassiveLevel = 1;

    /// <summary>
    /// Instead of applying rust overlay, transform this surface into this on rusting, if not null
    /// </summary>
    [DataField, NeverPushInheritance]
    public EntProtoId? TransformsInto;
}
