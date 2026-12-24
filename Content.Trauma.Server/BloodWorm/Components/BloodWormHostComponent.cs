// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
namespace Content.Trauma.Server.BloodWorm.Components;

[RegisterComponent]
public sealed partial class BloodWormHostComponent : Component
{
    [DataField(required: true)]
    public EntityUid Worm;

    /// <summary>
    /// Mind that originally owned this host body before the worm took control.
    /// </summary>
    public EntityUid? OriginalMind;

    public EntityUid? SpitActionEntity;
    public EntityUid? InjectActionEntity;
    public EntityUid? LeaveActionEntity;
    public EntityUid? ReviveActionEntity;
    public bool HadBloodWormFaction = false;
    public bool WormNpcWasAwake = false;
    public EntityUid? WormMind;
    public bool WormMindPreventGhosting = false;

    public float CachedBloodVolume = 0f;



}
