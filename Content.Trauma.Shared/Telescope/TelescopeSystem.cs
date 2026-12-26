// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Camera;
using Content.Shared.Movement.Systems;
using Content.Trauma.Shared.Viewcone;

namespace Content.Trauma.Shared.Telescope;

public sealed partial class TelescopeSystem : EntitySystem
{
    [Dependency] private SharedContentEyeSystem _contentEye = default!;

    [SubscribeLocalEvent]
    private void OnGetEyeOffset(Entity<TelescopeComponent> ent, ref GetEyeOffsetEvent args)
    {
        args.Offset += ent.Comp.Offset;
    }

    [SubscribeLocalEvent]
    private void OnModifyViewAngle(Entity<TelescopeComponent> ent, ref ModifyViewconeAngleEvent args)
    {
        var max = 0.8f / ent.Comp.Divisor;
        var fraction = Math.Clamp(ent.Comp.Offset.Length() / max, 0f, 1f);
        args.ModifyAngle(float.Lerp(1f, ent.Comp.ViewAngleMultiplier, fraction));
    }

    [SubscribeLocalEvent]
    private void OnOffsetChanged(TelescopeOffsetEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } uid
            || !TryComp<TelescopeComponent>(uid, out var comp)
            || !TryComp<EyeComponent>(uid, out var eye))
            return;

        var offset = msg.Offset;
        if (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y))
            return;

        // never trust the client further than the mouse can actually reach
        var max = 0.8f / comp.Divisor;
        if (offset.Length() > max)
            offset = Vector2.Normalize(offset) * max;

        comp.Offset = offset;
        Dirty(uid, comp);
        _contentEye.UpdateEyeOffset((uid, eye));
    }
}

[Serializable, NetSerializable]
public sealed class TelescopeOffsetEvent : EntityEventArgs
{
    public Vector2 Offset;
}
