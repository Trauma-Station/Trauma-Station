// SPDX-License-Identifier: AGPL-3.0-or-later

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
    public bool GrantedLanguageKnowledge = false;
    public bool WormNpcWasAwake = false;
    public EntityUid? WormMind;
    public bool WormMindPreventGhosting = false;

    public float CachedBloodVolume = 0f;
}
