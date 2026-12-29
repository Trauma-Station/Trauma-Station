// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Camera;
using Content.Shared.Movement.Systems;
using Content.Trauma.Shared.Viewcone;

namespace Content.Trauma.Shared.Look;

public sealed partial class LookSystem : EntitySystem
{
    [Dependency] private SharedContentEyeSystem _contentEye = default!;

    [Dependency] private EntityQuery<LookComponent> _query;
    [Dependency] private EntityQuery<EyeComponent> _eyeQuery;

    [SubscribeLocalEvent]
    private void OnGetEyeOffset(Entity<LookComponent> ent, ref GetEyeOffsetEvent args)
    {
        args.Offset += ent.Comp.Offset;
    }

    [SubscribeLocalEvent]
    private void OnModifyViewAngle(Entity<LookComponent> ent, ref ModifyViewconeAngleEvent args)
    {
        var fraction = Math.Clamp(ent.Comp.Offset.Length() / ent.Comp.MaxOffset, 0f, 1f);
        args.ModifyAngle(float.Lerp(1f, ent.Comp.ViewAngleMultiplier, fraction));
    }

    [SubscribeLocalEvent]
    private void OnOffsetChanged(LookOffsetEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } uid
            || !_query.TryComp(uid, out var comp)
            || !_eyeQuery.TryComp(uid, out var eye))
            return;

        var offset = msg.Offset;
        if (!float.IsFinite(offset.X) || !float.IsFinite(offset.Y))
            return;

        // never trust the client further than the mouse can actually reach
        if (offset.LengthSquared() > comp.MaxOffsetSquared)
            offset = Vector2.Normalize(offset) * comp.MaxOffset;

        comp.Offset = offset;
        Dirty(uid, comp);
        _contentEye.UpdateEyeOffset((uid, eye));
    }
}

[Serializable, NetSerializable]
public sealed class LookOffsetEvent : EntityEventArgs
{
    public Vector2 Offset;
}
