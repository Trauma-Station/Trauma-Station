// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.Physics.ComplexJoint;

namespace Content.Trauma.Server.Physics;

public sealed partial class ComplexJointVisualsSystem : SharedComplexJointVisualsSystem
{
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromMilliseconds(200);
    private TimeSpan _nextUpdate;

    private readonly Dictionary<string, HashSet<EntityUid>> _updatedIds = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = Timing.CurTime;

        if (now < _nextUpdate)
            return;

        _nextUpdate = now + UpdateInterval;

        var query = EntityQueryEnumerator<ComplexJointVisualsComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            _updatedIds.Clear();

            foreach (var (netEnt, data) in comp.Data)
            {
                var expired = data.Duration is { } duration && data.CreationTime is { } creationTime && duration < now - creationTime;
                if (expired || !TryGetEntity(netEnt, out var target) || TerminatingOrDeleted(target.Value) ||
                    data.MaxRange is { } maxRange && !TransformSystem.InRange(target.Value, uid, maxRange))
                {
                    comp.Data.Remove(netEnt);
                    continue;
                }

                if (_updatedIds.TryGetValue(data.Id, out var set))
                    set.Add(target.Value);
                else
                    _updatedIds[data.Id] = [target.Value];

                BeamCollision(uid, target.Value, data);
            }

            var ev = new ComplexJointUpdateEvent(uid, _updatedIds);
            RaiseLocalEvent(uid, ref ev);

            Dirty(uid, comp);
        }
    }
}
