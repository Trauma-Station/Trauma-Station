// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Dataset;
using Content.Shared.EntityConditions;

namespace Content.Trauma.Shared.Heretic.Components.Side;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class HereticKnowledgeRitualComponent : Component
{
    /// <summary>
    /// Dataset of strings (which are meant to be entity condition proto IDs) -> number of rolls
    /// </summary>
    [DataField(required: true)]
    public Dictionary<ProtoId<DatasetPrototype>, int> Datasets;

    /// <summary>
    /// Selected ingredients
    /// Generated automatically, don't set this in yaml
    /// </summary>
    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<EntityConditionPrototype>, int> Ingredients = new();

    [DataField]
    public LocId FallbackIngredientName = "heretic-ritual-ingredient-unknown";
}
