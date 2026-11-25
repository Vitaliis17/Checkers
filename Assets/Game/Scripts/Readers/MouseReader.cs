using System;
using UnityEngine.InputSystem;
using UnityEngine;
using Zenject;
using R3;

public class MouseReader : IHaveMouseEvent, IInitializable, IDisposable
{
    private Action _actions;
    private InputAction _pointerPress;

    public Observable<Vector2> PositionChanged { get; private set; }

    public void Initialize()
    {
        _actions = new Action();
        _pointerPress = _actions.Gameplay.Mouse;
        _pointerPress.AddBinding("<Touchscreen>/primaryTouch/press");

        PositionChanged = Observable.FromEvent<InputAction.CallbackContext>(
            handler => _pointerPress.performed += handler,
            handler => _pointerPress.performed -= handler
        ).Select(ReadPosition);

        _pointerPress.Enable();
    }

    public void Dispose()
        => _actions?.Dispose();

    private Vector2 ReadPosition(InputAction.CallbackContext context)
        => context.control.device is Touchscreen touch
            ? touch.primaryTouch.position.ReadValue()
            : ((Mouse)context.control.device).position.ReadValue();
}
