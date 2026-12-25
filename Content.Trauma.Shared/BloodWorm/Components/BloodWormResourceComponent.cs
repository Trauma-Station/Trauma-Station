// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Alert;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Audio;

namespace Content.Trauma.Shared.BloodWorm.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class BloodWormResourceComponent : Component
{
    [DataField, AutoNetworkedField]
    public int BloodAmount;

    [DataField, AutoNetworkedField]
    public float SpitBlood;

    [DataField, AutoNetworkedField]
    public float ConsumedBlood;

    [DataField, AutoNetworkedField]
    public float MatureCost;

    [DataField, AutoNetworkedField]
    public bool CanMature;

    [DataField, AutoNetworkedField]
    public EntProtoId SpitProjectile = "BulletBloodWormSpit";

    [DataField, AutoNetworkedField]
    public float SpitProjectileSpeed = 18f;

    [DataField, AutoNetworkedField]
    public SoundSpecifier SpitSound = new SoundPathSpecifier("/Audio/Weapons/Xeno/alien_spitacid.ogg");

    [DataField, AutoNetworkedField]
    public SoundSpecifier MatureSound = new SoundPathSpecifier("/Audio/Effects/Changeling/devour_windup.ogg");

    [DataField]
    public ProtoId<AlertPrototype> BloodAlert = "BloodWormBlood";
}
