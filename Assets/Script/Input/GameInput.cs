using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Centraliza lecturas del New Input System (Mouse, Touch y Teclado) para PC y Android.
/// </summary>
public static class GameInput
{
    private static readonly List<RaycastResult> UiRaycastBuffer = new List<RaycastResult>();

    public static bool IsTouchActive
    {
        get
        {
            if (Touchscreen.current == null)
                return false;

            var primary = Touchscreen.current.primaryTouch;
            if (primary.press.isPressed || primary.press.wasPressedThisFrame || primary.press.wasReleasedThisFrame)
                return true;

            var touches = Touchscreen.current.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var p = touches[i].press;
                if (p.isPressed || p.wasPressedThisFrame || p.wasReleasedThisFrame)
                    return true;
            }

            return false;
        }
    }

    public static bool IsTouchPointer(PointerEventData eventData)
    {
        if (IsTouchActive)
            return true;

        return eventData != null && eventData.pointerId > 0;
    }

    public static Vector2 PointerScreenPosition
    {
        get
        {
            if (Touchscreen.current != null)
            {
                var primary = Touchscreen.current.primaryTouch;
                if (primary.press.isPressed || primary.press.wasPressedThisFrame || primary.press.wasReleasedThisFrame)
                    return primary.position.ReadValue();
            }

            if (Pointer.current != null)
                return Pointer.current.position.ReadValue();

            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();

            return Vector2.zero;
        }
    }

    public static bool IsPrimaryPressed
    {
        get
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
                return true;

            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
                return true;

            return Pointer.current != null && Pointer.current.press.isPressed;
        }
    }

    public static bool WasPrimaryPressedThisFrame
    {
        get
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
                return true;

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                return true;

            return Pointer.current != null && Pointer.current.press.wasPressedThisFrame;
        }
    }

    public static bool WasPrimaryReleasedThisFrame
    {
        get
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
                return true;

            if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
                return true;

            return Pointer.current != null && Pointer.current.press.wasReleasedThisFrame;
        }
    }

    public static bool WasSecondaryPressedThisFrame
    {
        get
        {
            return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        }
    }

    public static bool HasMousePresent
    {
        get
        {
            return Mouse.current != null && !IsTouchActive;
        }
    }

    public static bool WasEscapePressedThisFrame
    {
        get
        {
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        }
    }

    /// <summary>
    /// Devuelve true solo si el puntero está sobre un elemento UI interactivo
    /// (ignorando fondos como FondoCanvas/Image y colliders 3D del tablero).
    /// </summary>
    public static bool IsPointerOverBlockingUI(Vector2 screenPos, Transform ignoreRoot = null)
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = screenPos
        };

        UiRaycastBuffer.Clear();
        EventSystem.current.RaycastAll(eventData, UiRaycastBuffer);

        for (int i = 0; i < UiRaycastBuffer.Count; i++)
        {
            GameObject hitObj = UiRaycastBuffer[i].gameObject;
            if (hitObj == null)
                continue;

            if (ignoreRoot != null && (hitObj.transform == ignoreRoot || hitObj.transform.IsChildOf(ignoreRoot)))
                continue;

            if (!(UiRaycastBuffer[i].module is GraphicRaycaster))
                continue;

            if (hitObj.GetComponentInParent<Selectable>() != null ||
                hitObj.GetComponentInParent<IPointerClickHandler>() != null ||
                hitObj.GetComponentInParent<IDragHandler>() != null)
            {
                return true;
            }
        }

        return false;
    }
}
