// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Blocking;
using Content.Shared.Blocking.Components;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Hands;
using Content.Shared.Movement.Systems;
using Content.Trauma.Common.Blocking;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared.Blocking;

public sealed partial class ShieldRaiseSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private BlockingSystem _blocking = default!;
    [Dependency] private SharedStaminaSystem _stamina = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;

    [Dependency] private EntityQuery<BlockingComponent> _blockQuery;
    [Dependency] private EntityQuery<StaminaComponent> _staminaQuery;

    private static readonly TimeSpan DrainInterval = TimeSpan.FromSeconds(1);

    [SubscribeLocalEvent]
    private void OnRaised(Entity<ShieldRaiseComponent> ent, ref ShieldRaisedEvent args)
    {
        if (args.Raised)
        {
            var active = EnsureComp<ActiveShieldRaiseComponent>(ent);
            active.User = args.User;
            active.NextDrain = _timing.CurTime + DrainInterval;
            Dirty(ent, active);
        }
        else
        {
            RemCompDeferred<ActiveShieldRaiseComponent>(ent);
        }

        _movement.RefreshMovementSpeedModifiers(args.User);
    }

    [SubscribeLocalEvent]
    private void OnRefreshSpeed(Entity<ShieldRaiseComponent> ent, ref HeldRelayedEvent<RefreshMovementSpeedModifiersEvent> args)
    {
        if (_blockQuery.TryComp(ent, out var blocking) && blocking.IsRaised)
            args.Args.ModifySpeed(ent.Comp.SpeedModifier, ent.Comp.SpeedModifier);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<ActiveShieldRaiseComponent, ShieldRaiseComponent, BlockingComponent>();
        while (query.MoveNext(out var uid, out var active, out var shield, out var blocking))
        {
            if (!blocking.IsRaised || _timing.CurTime < active.NextDrain)
                continue;

            active.NextDrain += DrainInterval;
            Dirty(uid, active);

            _stamina.TakeStaminaDamage(active.User, shield.StaminaPerSecond, visual: false, ignoreResist: true);

            if (_staminaQuery.TryComp(active.User, out var stamina) && stamina.Critical)
                _blocking.LowerShield((uid, blocking), active.User);
        }
    }
}
