// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Trauma.Server.BloodWorm.Objectives.Components;
using Content.Shared.Mind;
using Content.Shared.Objectives.Components;
using Content.Shared.Roles;
using Content.Trauma.Shared.BloodWorm;
using Robust.Server.GameObjects;

namespace Content.Trauma.Server.BloodWorm.Objectives.Systems;

public sealed partial class BloodWormReproductionConditionSystem : EntitySystem
{
    [Dependency] private SharedRoleSystem _roles = default!;
    [Dependency] private MetaDataSystem _meta = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BloodWormReproductionConditionComponent, ObjectiveGetProgressEvent>(OnGetProgress);
        SubscribeLocalEvent<BloodWormReproductionConditionComponent, ObjectiveAfterAssignEvent>(OnAfterAssign);
    }

    private void OnGetProgress(Entity<BloodWormReproductionConditionComponent> ent, ref ObjectiveGetProgressEvent args)
    {
        var required = Math.Max(1, ent.Comp.RequiredWormCount);
        var totalWormMinds = 0;

        var query = EntityQueryEnumerator<MindComponent>();
        while (query.MoveNext(out var mindUid, out var mind))
        {
            if (_roles.MindHasRole<BloodWormRoleComponent>((mindUid, (MindComponent?) mind), out _))
                totalWormMinds++;
        }

        args.Progress = Math.Clamp(totalWormMinds / (float) required, 0f, 1f);
    }

    private void OnAfterAssign(EntityUid uid, BloodWormReproductionConditionComponent comp, ref ObjectiveAfterAssignEvent args)
    {
        _meta.SetEntityName(uid, Loc.GetString("objective-blood-worm-reproduction-title", ("count", comp.RequiredWormCount)), args.Meta);
        _meta.SetEntityDescription(uid, Loc.GetString("objective-blood-worm-reproduction-description", ("count", comp.RequiredWormCount)), args.Meta);
    }
}
