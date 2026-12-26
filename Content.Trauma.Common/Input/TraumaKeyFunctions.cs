// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Input;

namespace Content.Trauma.Common.Input;

[KeyFunctions]
public static class TraumaKeyFunctions
{
    public static readonly BoundKeyFunction OpenMartialArtsMenu = "OpenMartialArtsMenu";
    public static readonly BoundKeyFunction Tackle = "Tackle";
    public static readonly BoundKeyFunction FocusCollectiveMindChat = "FocusCollectiveMindChatWindow";
    public static readonly BoundKeyFunction OpenLanguageMenu = "OpenLanguageMenu";
    public static readonly BoundKeyFunction ResistGrab = "ResistGrab";
    public static readonly BoundKeyFunction NetBandwidth = "NetBandwidth";
    public static readonly BoundKeyFunction Strafe = "Strafe";

    // Mouse Wheel
    public static readonly BoundKeyFunction ZoomMod = "ZoomMod";
    public static readonly BoundKeyFunction RotateMod = "RotateMod";
    public static readonly BoundKeyFunction LookUp = "LookUp";
    public static readonly BoundKeyFunction TargetingMod = "TargetingMod";

    // Targeting
    public static readonly BoundKeyFunction TargetHead = "TargetHead";
    public static readonly BoundKeyFunction TargetChest = "TargetChest";
    public static readonly BoundKeyFunction TargetGroin = "TargetGroin";
    public static readonly BoundKeyFunction TargetLeftArm = "TargetLeftArm";
    public static readonly BoundKeyFunction TargetLeftHand = "TargetLeftHand";
    public static readonly BoundKeyFunction TargetRightArm = "TargetRightArm";
    public static readonly BoundKeyFunction TargetRightHand = "TargetRightHand";
    public static readonly BoundKeyFunction TargetLeftLeg = "TargetLeftLeg";
    public static readonly BoundKeyFunction TargetLeftFoot = "TargetLeftFoot";
    public static readonly BoundKeyFunction TargetRightLeg = "TargetRightLeg";
    public static readonly BoundKeyFunction TargetRightFoot = "TargetRightFoot";
}
