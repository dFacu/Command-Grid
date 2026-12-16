using UnityEngine;

/// <summary>
/// Mantiene el objeto mirando siempre hacia la cámara principal al rotar el tablero.
/// </summary>
public class SpriteBillboard : MonoBehaviour
{
    [SerializeField] private bool lockVerticalAxis = false;

    private Camera mainCam;

    private void LateUpdate()
    {
        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam == null)
            return;

        if (lockVerticalAxis)
        {
            Vector3 forward = mainCam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
                transform.forward = forward.normalized;
        }
        else
        {
            transform.forward = mainCam.transform.forward;
        }
    }
}
