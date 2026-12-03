// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.FixedPoint;
using Content.Shared.Store;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.EntityEffects;

/// <summary>
/// Adds knowledge points to heretic, should be applied on mind
/// </summary>
public sealed partial class UpdateHereticKnowledge : EntityEffectBase<UpdateHereticKnowledge>
{
    [DataField(required: true)]
    public Dictionary<ProtoId<CurrencyPrototype>, FixedPoint2> Knowledge;
}

public sealed partial class UpdateHereticKnowledgeEffectSystem : EntityEffectSystem<HereticComponent, UpdateHereticKnowledge>
{
    [Dependency] private SharedHereticSystem _heretic = default!;

    protected override void Effect(Entity<HereticComponent> ent, ref EntityEffectEvent<UpdateHereticKnowledge> args)
    {
        _heretic.UpdateMindKnowledge(ent.AsNullable(), null, args.Effect.Knowledge);
    }
}
