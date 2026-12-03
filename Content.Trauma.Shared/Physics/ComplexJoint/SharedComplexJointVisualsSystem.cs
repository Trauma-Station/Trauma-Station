// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Timing;

namespace Content.Trauma.Shared.Physics.ComplexJoint;

public abstract partial class SharedComplexJointVisualsSystem : EntitySystem
{
    [Dependency] protected IGameTiming Timing = default!;
    [Dependency] protected SharedTransformSystem TransformSystem = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    public void ClearBeamJoints(Entity<ComplexJointVisualsComponent?> ent, string excludedId, EntityUid? target = null)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        TryGetNetEntity(target, out var netTarget);

        ent.Comp.Data = ent.Comp.Data.Where(x => netTarget is { } t && x.Key != t || x.Value.Id != excludedId)
            .ToDictionary();

        if (ent.Comp.Data.Count == 0)
            RemComp(ent.Owner, ent.Comp);
        else
            Dirty(ent.Owner, ent.Comp);
    }

    /// <summary>
    /// Adds complex joint comp on uidB and links it to uidA as data dictionary key
    /// </summary>
    public void CreateJoint(EntityUid uidA, EntityUid uidB, ComplexJointVisualsData data)
    {
        data.CreationTime = Timing.CurTime;
        var beam = EnsureComp<ComplexJointVisualsComponent>(uidB);
        beam.Data[GetNetEntity(uidA)] = data;
        Dirty(uidB, beam);
    }

    public Dictionary<NetEntity, ComplexJointVisualsData> GetJointData(ComplexJointVisualsComponent joint,
        string id)
    {
        return joint.Data.Where(x => x.Value.Id == id).ToDictionary();
    }

    public List<RayCastResults>? BeamCollision(EntityUid origin, EntityUid target, ComplexJointVisualsData data, bool raiseEvents = true)
    {
        if (!data.ShouldCollide)
            return null;

        var (originalOrigin, originalTarget) = (origin, target);

        if (data.ReverseBeam)
            (origin, target) = (target, origin);

        var originPos = TransformSystem.GetMapCoordinates(origin);
        var targetPos = TransformSystem.GetMapCoordinates(target);

        var dir = targetPos.Position - originPos.Position;

        var ray = new CollisionRay(originPos.Position, dir.Normalized(), (int) data.CollisionMask);
        var dist = dir.Length();
        if (data.MaxRange is { } maxRange)
            dist = Math.Min(dist, maxRange);

        var result = _physics.IntersectRay(originPos.MapId, ray, dist, origin, false).ToList();

        if (result.Count == 0 || !raiseEvents)
            return result;

        var parent = Transform(origin).ParentUid;

        foreach (var hit in result)
        {
            if (data.CollisionIgnoreTarget && hit.HitEntity == target)
                continue;

            if (data.CollisionIgnoreParent && hit.HitEntity == parent)
                continue;

            var ev = new ComplexJointCollisionEvent(originalOrigin, hit, originalTarget, data);
            RaiseLocalEvent(originalOrigin, ref ev);
            // We check for ReturnOnFirstHit here instead of passing it to IntersectRay,
            // because said method does not guarantee to return closest hit entity on "first" hit
            if (ev.BlockNextCollisions || data.ReturnOnFirstHit)
                break;
        }

        return result;
    }
}
