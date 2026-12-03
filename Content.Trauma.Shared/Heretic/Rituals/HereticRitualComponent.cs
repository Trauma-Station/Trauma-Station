// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Tag;

namespace Content.Trauma.Shared.Heretic.Rituals;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, EntityCategory("HereticRituals")]
public sealed partial class HereticRitualComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? RitualOwner;

    /// <summary>
    /// Events that get raised on the ritual entity
    /// </summary>
    [DataField(required: true)]
    public EntityEffect[] Effects = default!;

    /// <summary>
    /// Should this ritual play success animation if <see cref="Effects"/> succeeded
    /// </summary>
    [DataField]
    public bool SuccessEffects = true;

    /// <summary>
    /// Loc entry on ritual failure.
    /// May be overriden by ritual events
    /// </summary>
    [DataField]
    public LocId? CancelLoc;

    /// <summary>
    /// If entity with this tag is spawned by a ritual, it will be marked as heretic minion
    /// </summary>
    [DataField]
    public ProtoId<TagPrototype> ForceMinionTag = "ForceHereticMinion";
}
