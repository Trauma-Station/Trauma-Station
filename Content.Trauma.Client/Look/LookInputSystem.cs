// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.CombatMode;
using Content.Client.Viewport;
using Content.Trauma.Common.CCVar;
using Content.Trauma.Common.Input;
using Content.Trauma.Shared.Look;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Input.Binding;
using Robust.Shared.Timing;

namespace Content.Trauma.Client.Look;

public sealed partial class LookInputSystem : EntitySystem
{
    [Dependency] private InputSystem _inputSystem = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IEyeManager _eyeManager = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private CombatModeSystem _combat = default!;

    [Dependency] private EntityQuery<LookComponent> _query;
    [Dependency] private EntityQuery<EyeComponent> _eyeQuery;

    private const float Epsilon = 0.001f;

    private ScalingViewport? _viewport;
    private bool _lookInCombat;
    private bool _hold;
    private bool _toggled;
    private Vector2 _current;
    private Vector2 _lastSent;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, TraumaCVars.HoldLook, OnHoldChanged, true);
        Subs.CVar(_cfg, TraumaCVars.LookInCombat, value => _lookInCombat = value, true);
    }

    private void OnHoldChanged(bool hold)
    {
        _hold = hold;
        _toggled = false;
        _input.SetInputCommand(TraumaKeyFunctions.Look,
            hold ? null : InputCmdHandler.FromDelegate(_ => _toggled = !_toggled));
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_timing.ApplyingState || !_timing.IsFirstTimePredicted)
            return;

        if (_player.LocalEntity is not { } uid
            || !_query.TryComp(uid, out var comp)
            || !_eyeQuery.TryComp(uid, out var eye))
        {
            _toggled = false;
            _current = _lastSent = Vector2.Zero;
            return;
        }

        var target = GetTargetOffset(comp, eye);
        var t = 1f - MathF.Pow(1f - comp.LerpAmount, frameTime * 60f);
        _current = Vector2.Lerp(_current, target, t);
        if (IsCurrentClose(target))
            _current = target;

        if (_current == _lastSent || _current != target && IsCurrentClose(_lastSent))
            return;

        _lastSent = _current;
        RaisePredictiveEvent(new LookOffsetEvent { Offset = _current });
    }

    private bool IsCurrentClose(Vector2 other)
    {
        return Vector2.DistanceSquared(_current, other) < Epsilon * Epsilon;
    }

    private Vector2 GetTargetOffset(LookComponent comp, EyeComponent eye)
    {
        var active = _lookInCombat && _combat.IsInCombatMode() || (_hold
            ? _inputSystem.CmdStates.GetState(TraumaKeyFunctions.Look) == BoundKeyState.Down
            : _toggled);

        var mouse = _input.MouseScreenPosition;
        if (!active || !mouse.IsValid)
            return Vector2.Zero;

        if (_ui.MouseGetControl(mouse) is ScalingViewport viewport)
            _viewport = viewport;

        if (_viewport == null)
            return Vector2.Zero;

        var diff = mouse.Position - _eyeManager.WorldToScreen(eye.Eye.Position.Position + eye.Offset);
        var size = _viewport.PixelSize;
        var maxLength = Math.Min(size.X, size.Y) * 0.4f;
        var minLength = maxLength * 0.2f;

        var length = diff.Length();
        if (length <= minLength)
            return Vector2.Zero;

        diff *= (Math.Min(length, maxLength) - minLength) / length;
        var offset = diff / (maxLength * comp.Divisor);
        return new Angle(-eye.Rotation.Theta).RotateVec(new Vector2(offset.X, -offset.Y));
    }
}
