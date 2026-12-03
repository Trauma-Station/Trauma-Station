// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.Actions.Components;
using Content.Shared.EntityEffects;
using Content.Shared.Whitelist;

namespace Content.Trauma.Shared.EntityEffects;

public sealed partial class ReduceActionsCooldown : EntityEffectBase<ReduceActionsCooldown>
{
    [DataField]
    public EntityWhitelist? ActionWhitelist;

    [DataField]
    public TimeSpan MaxReduction = TimeSpan.FromSeconds(5);

    [DataField]
    public float MaxPercentReduction = 0.2f;
}

public sealed partial class ReduceActionsCooldownSystem : EntityEffectSystem<ActionsComponent, ReduceActionsCooldown>
{
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    protected override void Effect(Entity<ActionsComponent> entity, ref EntityEffectEvent<ReduceActionsCooldown> args)
    {
        foreach (var action in _actions.GetActions(entity, entity.Comp))
        {
            if (!_whitelist.IsWhitelistPass(args.Effect.ActionWhitelist, action))
                continue;

            if (action.Comp.Cooldown is not { } cd)
                continue;

            var curCd = cd.End - cd.Start;

            if (curCd <= TimeSpan.Zero)
                continue;

            var reduction = curCd * args.Effect.MaxPercentReduction;
            if (reduction > args.Effect.MaxReduction)
                reduction = args.Effect.MaxReduction;

            _actions.SetCooldown(action.AsNullable(), cd.Start - reduction, cd.End - reduction);
        }
    }
}
