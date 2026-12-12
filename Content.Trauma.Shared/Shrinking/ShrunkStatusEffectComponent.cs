// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.Shrinking;

[RegisterComponent, NetworkedComponent]
public sealed partial class ShrunkStatusEffectComponent : Component
{
    [DataField]
    public Vector2 OriginalSize;

    [DataField]
    public float Height = 0.5f;

    [DataField]
    public float Width = 0.5f;
};
