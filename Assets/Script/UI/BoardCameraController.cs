using UnityEngine;

/// <summary>
/// Permite rotar la cámara en las 4 caras alrededor del centro del tablero
/// y vuelve suavemente al lado del jugador al comenzar su turno.
/// </summary>
public class BoardCameraController : MonoBehaviour
{
    public static BoardCameraController Instance { get; private set; }

    [Header("Centro del tablero (8x5)")]
    [SerializeField] private Vector3 boardPivot = new Vector3(3.5f, 0f, 2f);
    [SerializeField] private float rotateLerpSpeed = 8f;

    private Vector3 baseOffset;
    private Quaternion baseRotation;
    private int quarterSteps = 0; // 0 = lado jugador, 1..3 = caras rotadas 90°
    private float currentAngleY = 0f;

    private void Awake()
    {
        Instance = this;
        baseOffset = transform.position - boardPivot;
        baseRotation = transform.rotation;
    }

    private void LateUpdate()
    {
        float targetAngle = quarterSteps * 90f;
        currentAngleY = Mathf.LerpAngle(currentAngleY, targetAngle, Time.unscaledDeltaTime * rotateLerpSpeed);

        Quaternion orbitRot = Quaternion.Euler(0f, currentAngleY, 0f);
        transform.position = boardPivot + (orbitRot * baseOffset);
        transform.rotation = orbitRot * baseRotation;
    }

    public void RotateRight()
    {
        quarterSteps = (quarterSteps + 1) % 4;
    }

    public void RotateLeft()
    {
        quarterSteps = (quarterSteps + 3) % 4;
    }

    public void ResetToPlayerSide()
    {
        quarterSteps = 0;
    }
}
