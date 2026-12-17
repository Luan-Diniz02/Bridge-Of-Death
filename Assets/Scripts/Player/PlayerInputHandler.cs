using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gerencia a leitura de input do jogador (Single Player via PlayerInput e Split-Screen via InputActionAsset clonado),
/// com detecção por borda de subida em cada eixo para eliminar disparos duplicados.
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    public event Action OnJumpPressed;
    public event Action OnSlidePressed;
    public event Action<int> OnHorizontalPressed;

    private PlayerInput playerInput;
    private float inputAxisDeadzone = 0.5f;

    // Input dedicado para modo Split-Screen (evita conflito de teclado compartilhado)
    private InputActionAsset runtimeInputActions;
    private InputActionMap runtimeActionMap;
    private InputAction runtimeMoveAction;
    private Action<InputAction.CallbackContext> runtimeCallback;

    private int lastInputX = 0;
    private int lastInputY = 0;

    public void Configure(PlayerInput inputComponent, float axisDeadzone)
    {
        playerInput = inputComponent;
        inputAxisDeadzone = Mathf.Clamp(axisDeadzone, 0.1f, 0.95f);
    }

    public void HandleMoveContext(InputAction.CallbackContext context, bool canProcess)
    {
        if (context.canceled)
        {
            ResetAxisState();
            return;
        }

        if (!context.performed || !canProcess) return;

        Vector2 input = context.ReadValue<Vector2>();
        int currX = input.x > inputAxisDeadzone ? 1 : (input.x < -inputAxisDeadzone ? -1 : 0);
        int currY = input.y > inputAxisDeadzone ? 1 : (input.y < -inputAxisDeadzone ? -1 : 0);

        if (currY != lastInputY)
        {
            if (currY > 0) OnJumpPressed?.Invoke();
            else if (currY < 0) OnSlidePressed?.Invoke();
        }

        if (currX != lastInputX && currX != 0)
        {
            OnHorizontalPressed?.Invoke(currX);
        }

        lastInputX = currX;
        lastInputY = currY;
    }

    public void ResetAxisState()
    {
        lastInputX = 0;
        lastInputY = 0;
    }

    public void DisableInput()
    {
        ResetAxisState();
        if (runtimeActionMap != null)
        {
            runtimeActionMap.Disable();
            return;
        }
        if (playerInput != null) playerInput.DeactivateInput();
    }

    public void EnableInput()
    {
        if (runtimeActionMap != null)
        {
            runtimeActionMap.Enable();
            return;
        }
        if (playerInput != null) playerInput.ActivateInput();
    }

    public void ConfigureMultiplayerInput(
        InputActionAsset sourceAsset,
        string actionMapName,
        InputDevice optionalGamepad,
        int playerIndex,
        Action<InputAction.CallbackContext> onMoveCallback)
    {
        if (sourceAsset == null)
        {
            Debug.LogWarning($"PlayerInputHandler (P{playerIndex + 1}): InputActionAsset nulo para modo multiplayer.");
            return;
        }

        CleanupRuntimeInput();

        if (playerInput != null)
        {
            playerInput.DeactivateInput();
            playerInput.enabled = false;
        }

        runtimeInputActions = Instantiate(sourceAsset);

        var devices = new List<InputDevice>();
        if (Keyboard.current != null) devices.Add(Keyboard.current);
        if (optionalGamepad != null) devices.Add(optionalGamepad);
        if (devices.Count > 0)
        {
            runtimeInputActions.devices = devices.ToArray();
        }

        runtimeCallback = onMoveCallback;
        runtimeActionMap = runtimeInputActions.FindActionMap(actionMapName, true);
        runtimeMoveAction = runtimeActionMap.FindAction("Move", true);
        runtimeMoveAction.performed += runtimeCallback;
        runtimeMoveAction.canceled += runtimeCallback;
        runtimeActionMap.Enable();
    }

    public void CleanupRuntimeInput()
    {
        if (runtimeMoveAction != null && runtimeCallback != null)
        {
            runtimeMoveAction.performed -= runtimeCallback;
            runtimeMoveAction.canceled -= runtimeCallback;
        }
        runtimeMoveAction = null;
        runtimeCallback = null;

        if (runtimeActionMap != null)
        {
            runtimeActionMap.Disable();
            runtimeActionMap = null;
        }

        if (runtimeInputActions != null)
        {
            Destroy(runtimeInputActions);
            runtimeInputActions = null;
        }
    }

    private void OnDestroy()
    {
        CleanupRuntimeInput();
    }
}
