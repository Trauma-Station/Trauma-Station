// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.CombatMode;
using Content.Client.Viewport;
using Content.Trauma.Common.CCVar;
using Content.Trauma.Common.Input;
using Content.Trauma.Shared.Telescope;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Input.Binding;
using Robust.Shared.Timing;

namespace Content.Trauma.Client.Telescope;

public sealed partial class TelescopeInputSystem : EntitySystem
{
    [Dependency] private InputSystem _inputSystem = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IEyeManager _eyeManager = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private CombatModeSystem _combat = default!;

    private bool _lookUpInCombat;

    private const float Epsilon = 0.001f;

    private ScalingViewport? _viewport;
    private bool _hold;
    private bool _toggled;
    private Vector2 _current;
    private Vector2 _lastSent;

    public override void Initialize()
    {
        base.Initialize();

        Subs.CVar(_cfg, TraumaCVars.HoldLookUp, OnHoldChanged, true);
        Subs.CVar(_cfg, TraumaCVars.LookUpInCombat, value => _lookUpInCombat = value, true);
    }

    private void OnHoldChanged(bool hold)
    {
        _hold = hold;
        _toggled = false;
        _input.SetInputCommand(TraumaKeyFunctions.LookUp,
            hold ? null : InputCmdHandler.FromDelegate(_ => _toggled = !_toggled));
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_timing.ApplyingState || !_timing.IsFirstTimePredicted)
            return;

        if (_player.LocalEntity is not { } uid
            || !TryComp<TelescopeComponent>(uid, out var comp)
            || !TryComp<EyeComponent>(uid, out var eye))
        {
            _toggled = false;
            _current = _lastSent = Vector2.Zero;
            return;
        }

        var target = GetTargetOffset(comp, eye);
        var t = 1f - MathF.Pow(1f - comp.LerpAmount, frameTime * 60f);
        _current = Vector2.Lerp(_current, target, t);
        if (Vector2.DistanceSquared(_current, target) < Epsilon * Epsilon)
            _current = target;

        if (_current == _lastSent
            || _current != target && Vector2.DistanceSquared(_current, _lastSent) < Epsilon * Epsilon)
            return;

        _lastSent = _current;
        RaisePredictiveEvent(new TelescopeOffsetEvent { Offset = _current });
    }

    private Vector2 GetTargetOffset(TelescopeComponent comp, EyeComponent eye)
    {
        var active = _lookUpInCombat && _combat.IsInCombatMode() || (_hold
            ? _inputSystem.CmdStates.GetState(TraumaKeyFunctions.LookUp) == BoundKeyState.Down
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
        var divisor = maxLength * comp.Divisor;
        var offset = new Vector2(diff.X / divisor, -diff.Y / divisor);
        return new Angle(-eye.Rotation.Theta).RotateVec(offset);
    }
}
