using UnityEngine;
using UnityEngine.InputSystem;

public interface IJumpInputSource
{
    bool WasJumpPressedThisFrame();
    bool WasFastFallRequestedThisFrame();
}

public sealed class PointerAndKeyboardJumpInput : IJumpInputSource
{
    const float SwipeDownThresholdPixels = 60f;

    Vector2 pressStartPosition;
    bool fastFallConsumedThisPress;

    public bool WasJumpPressedThisFrame()
    {
        bool pointerPressed = Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        bool spacePressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        return pointerPressed || spacePressed;
    }

    public bool WasFastFallRequestedThisFrame()
    {
        bool keyPressed = Keyboard.current != null &&
            (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame);

        if (Pointer.current == null) return keyPressed;

        // Registra el inicio del arrastre en el mismo press que ya usa el salto (un tap corto
        // salta; si ese mismo dedo/click sigue abajo y baja lo suficiente, cuenta como slide).
        if (Pointer.current.press.wasPressedThisFrame)
        {
            pressStartPosition = Pointer.current.position.ReadValue();
            fastFallConsumedThisPress = false;
        }

        bool swipeDetected = false;
        if (Pointer.current.press.isPressed && !fastFallConsumedThisPress)
        {
            float draggedDown = pressStartPosition.y - Pointer.current.position.ReadValue().y;
            if (draggedDown >= SwipeDownThresholdPixels)
            {
                swipeDetected = true;
                fastFallConsumedThisPress = true; // un solo disparo por gesto, no uno por frame mientras se mantiene abajo
            }
        }

        return keyPressed || swipeDetected;
    }
}
