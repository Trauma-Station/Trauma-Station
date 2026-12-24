// Ported from Ganimed14 PR #400, commit 7c1c4b0a8c162927d8a53dfb93b0961616743e0b (AGPL-3.0-or-later).
using Content.Shared.Chemistry.Reagent;
using Robust.Shared.Prototypes;
using Content.Shared.DoAfter;
using Robust.Shared.Audio;

namespace Content.Trauma.Server.BloodWorm.Components;

public enum BloodWormStage : byte
{
    Cocoon,
    Hatchling,
    Juvenile,
    Adult
}

[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class BloodWormComponent : Component
{
    [DataField]
    public BloodWormStage Stage = BloodWormStage.Hatchling;

    [DataField]
    public float BloodResource = 80f;

    [DataField]
    public float MaxBloodResource = 80f;

    [DataField]
    public float ConsumedBlood = 0f;

    [DataField]
    public float SyntheticBloodConsumed = 0f;

    [DataField]
    public float MaxSyntheticBloodGain = 1000f;

    [DataField]
    public float SyntheticEfficiency = 0.7f;

    [DataField]
    public float HatchlingMatureThreshold = 500f;

    [DataField]
    public float JuvenileMatureThreshold = 1000f;

    /// <summary>
    /// If the host has any of these reagents in their bloodstream,
    /// the worm will automatically leave the host.
    /// </summary>
    [DataField]
    public List<ProtoId<ReagentPrototype>> LeaveHostReagents = new();

    [DataField]
    public float HostBleedDamageMultiplier = 4f;

    [DataField]
    public float RegenPerSecond = 0.3f;

    [DataField]
    public EntityUid? Host;

    [DataField]
    public string HostContainerId = "blood-worm";

    [DataField]
    public EntProtoId? LeechAction = "ActionBloodWormLeechHatchling";

    [DataField]
    public EntProtoId? InvadeAction = "ActionBloodWormInvade";

    [DataField]
    public EntProtoId? SpitAction;

    [DataField]
    public EntProtoId? MatureAction = "ActionBloodWormMature";

    [DataField]
    public EntProtoId? InjectAction;

    [DataField]
    public EntProtoId? LeaveHostAction = "ActionBloodWormLeaveHost";

    [DataField]
    public EntProtoId? ReviveHostAction;

    [DataField]
    public EntProtoId SpitProjectile = "BulletAcid";

    [DataField]
    public float SpitProjectileSpeed = 18f;

    [DataField]
    public EntProtoId? CocoonHatchPrototype;

    [DataField]
    public float CocoonHatchDelay = 30f;

    [DataField]
    public int CocoonSpawnHatchlings = 0;

    [DataField]
    public bool CocoonResetProgress = false;

    public float CocoonAccumulator = 0f;

    [AutoPausedField]
    public TimeSpan LastUpdate;

    public EntityUid? LeechActionEntity;
    public EntityUid? InvadeActionEntity;
    public EntityUid? SpitActionEntity;
    public EntityUid? MatureActionEntity;

    public DoAfterId? LeechDoAfter;

    [DataField]
    public SoundSpecifier EnterHostSound = new SoundPathSpecifier("/Audio/Weapons/Xeno/alien_claw_flesh2.ogg");

    [DataField]
    public SoundSpecifier LeaveHostSound = new SoundPathSpecifier("/Audio/Effects/gib2.ogg");

    [DataField]
    public SoundSpecifier SpitSound = new SoundPathSpecifier("/Audio/Weapons/Xeno/alien_spitacid.ogg");

    [DataField]
    public SoundSpecifier CocoonFormSound = new SoundPathSpecifier("/Audio/Effects/Chemistry/bubbles.ogg");

    [DataField]
    public SoundSpecifier CocoonHatchSound = new SoundPathSpecifier("/Audio/Effects/gib1.ogg");

    [DataField]
    public SoundSpecifier LeechTickSound = new SoundPathSpecifier("/Audio/Effects/Fluids/slosh.ogg");
}
