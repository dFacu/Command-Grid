using UnityEngine;

/// <summary>
/// Anima suavemente el indicador flotante sobre la cabeza de la unidad actualmente seleccionada.
/// </summary>
public class SelectionOverheadPulse : MonoBehaviour
{
    [SerializeField] private float floatAmplitude = 0.05f;
    [SerializeField] private float floatSpeed = 4.2f;
    [SerializeField] private float pulseScale = 0.10f;

    private Vector3 baseLocalPos;
    private Vector3 baseLocalScale;
    private bool initialized;

    private void Awake()
    {
        CacheBaseTransform();
    }

    private void OnEnable()
    {
        CacheBaseTransform();
    }

    private void OnDisable()
    {
        if (!initialized)
            return;

        transform.localPosition = baseLocalPos;
        transform.localScale = baseLocalScale;
    }

    private void Update()
    {
        if (!initialized)
            return;

        float wave = Mathf.Sin(Time.unscaledTime * floatSpeed);
        transform.localPosition = baseLocalPos + new Vector3(0f, wave * floatAmplitude, 0f);
        float s = 1f + Mathf.Abs(wave) * pulseScale;
        transform.localScale = baseLocalScale * s;
    }

    /// <summary>Guarda la posición y escala originales configuradas en el Prefab.</summary>
    private void CacheBaseTransform()
    {
        if (initialized)
            return;

        baseLocalPos = transform.localPosition;
        baseLocalScale = transform.localScale;
        initialized = true;
    }
}
