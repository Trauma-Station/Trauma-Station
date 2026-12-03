// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.EntityEffects;
using Content.Shared.Tag;
using Content.Trauma.Shared.Heretic.Components;
using Content.Trauma.Shared.Heretic.Systems;

namespace Content.Trauma.Shared.Heretic.EntityEffects;

/// <summary>
/// Removes rituals from heretic based on their tags, should be applied on mind
/// </summary>
public sealed partial class RemoveHereticRituals : EntityEffectBase<RemoveHereticRituals>
{
    [DataField(required: true)]
    public List<ProtoId<TagPrototype>> RitualTags = new();
}

public sealed partial class RemoveHereticRitualsEffectSystem : EntityEffectSystem<HereticComponent, RemoveHereticRituals>
{
    [Dependency] private SharedHereticSystem _heretic = default!;

    protected override void Effect(Entity<HereticComponent> ent, ref EntityEffectEvent<RemoveHereticRituals> args)
    {
        _heretic.RemoveRituals(ent.AsNullable(), args.Effect.RitualTags);
    }
}
