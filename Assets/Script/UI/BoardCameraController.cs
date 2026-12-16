using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Permite rotar la cámara suavemente arrastrando con clic derecho (PC) o deslizando en pantalla táctil,
/// y vuelve al lado del jugador al comenzar su turno.
/// </summary>
public class BoardCameraController : MonoBehaviour
{
    public static BoardCameraController Instance { get; private set; }

    [Header("Centro del tablero (8x5)")]
    [SerializeField] private Vector3 boardPivot = new Vector3(3.5f, 0f, 2f);
    [SerializeField] private float dragSensitivity = 0.25f;
    [SerializeField] private float returnLerpSpeed = 8f;

    private Vector3 baseOffset;
    private Quaternion baseRotation;
    private float targetAngleY = 0f;
    private float currentAngleY = 0f;

    private bool isDraggingCamera;
    private Vector2 lastPointerPos;

    private void Awake()
    {
        Instance = this;
        baseOffset = transform.position - boardPivot;
        baseRotation = transform.rotation;
    }

    private void Update()
    {
        HandlePointerDrag();
    }

    private void LateUpdate()
    {
        currentAngleY = Mathf.LerpAngle(currentAngleY, targetAngleY, Time.unscaledDeltaTime * returnLerpSpeed);
        Quaternion orbitRot = Quaternion.Euler(0f, currentAngleY, 0f);
        transform.position = boardPivot + (orbitRot * baseOffset);
        transform.rotation = orbitRot * baseRotation;
    }

    private void HandlePointerDrag()
    {
        if (TurnManager.Instance != null && (TurnManager.Instance.IsGameOver || TurnManager.Instance.IsPaused))
        {
            isDraggingCamera = false;
            return;
        }

        // PC: arrastrar con clic derecho
        if (Mouse.current != null)
        {
            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                isDraggingCamera = true;
                lastPointerPos = Mouse.current.position.ReadValue();
            }
            else if (Mouse.current.rightButton.isPressed && isDraggingCamera)
            {
                Vector2 pos = Mouse.current.position.ReadValue();
                float deltaX = pos.x - lastPointerPos.x;
                lastPointerPos = pos;
                targetAngleY += deltaX * dragSensitivity;
                return;
            }
            else if (Mouse.current.rightButton.wasReleasedThisFrame)
            {
                isDraggingCamera = false;
            }
        }

        // Celular: deslizar con el dedo cuando no está sobre UI ni en selección de carta/teletransporte
        if (Touchscreen.current != null && !CardMovement.IsTeleportSelectingDestination && !UnitReserveController.IsSelectingSpawnTile)
        {
            var touch = Touchscreen.current.primaryTouch;
            if (touch.press.wasPressedThisFrame)
            {
                Vector2 pos = touch.position.ReadValue();
                if (!GameInput.IsPointerOverBlockingUI(pos))
                {
                    isDraggingCamera = true;
                    lastPointerPos = pos;
                }
            }
            else if (touch.press.isPressed && isDraggingCamera)
            {
                Vector2 pos = touch.position.ReadValue();
                float deltaX = pos.x - lastPointerPos.x;
                lastPointerPos = pos;
                targetAngleY += deltaX * dragSensitivity;
            }
            else if (touch.press.wasReleasedThisFrame)
            {
                isDraggingCamera = false;
            }
        }
    }

    public void RotateRight()
    {
        targetAngleY += 90f;
    }

    public void RotateLeft()
    {
        targetAngleY -= 90f;
    }

    public void ResetToPlayerSide()
    {
        targetAngleY = 0f;
    }
}
