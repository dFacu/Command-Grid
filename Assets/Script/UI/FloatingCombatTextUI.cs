using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Texto flotante mundial para feedback numérico de daño, curación y escudo sobre las unidades.
/// </summary>
public class FloatingCombatTextUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float riseDistance = 0.9f;
    [SerializeField] private float duration = 0.85f;

    private Camera mainCamera;

    public static void Spawn(Vector3 worldPos, string text, Color color)
    {
        FloatingCombatTextUI prefab = Resources.Load<FloatingCombatTextUI>("UI/FloatingCombatText");
        if (prefab == null)
            return;

        Vector3 offset = new Vector3(Random.Range(-0.18f, 0.18f), 1.35f, 0f);
        FloatingCombatTextUI inst = Instantiate(prefab, worldPos + offset, Quaternion.identity);
        inst.Initialize(text, color);
    }

    public void Initialize(string text, Color color)
    {
        mainCamera = Camera.main;

        if (valueText != null)
        {
            valueText.text = text;
            valueText.color = color;
        }

        StartCoroutine(AnimateRoutine());
    }

    private IEnumerator AnimateRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 endPos = startPos + Vector3.up * riseDistance;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (mainCamera == null)
                mainCamera = Camera.main;

            if (mainCamera != null)
                transform.rotation = mainCamera.transform.rotation;

            float eased = 1f - Mathf.Pow(1f - t, 2f);
            transform.position = Vector3.Lerp(startPos, endPos, eased);

            if (canvasGroup != null)
            {
                canvasGroup.alpha = t < 0.6f ? 1f : 1f - ((t - 0.6f) / 0.4f);
            }

            yield return null;
        }

        Destroy(gameObject);
    }
}
