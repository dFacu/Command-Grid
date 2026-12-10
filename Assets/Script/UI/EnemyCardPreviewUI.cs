using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Muestra temporalmente en pantalla la carta que acaba de jugar la IA para mayor claridad en combate.
/// </summary>
public class EnemyCardPreviewUI : MonoBehaviour
{
    public static EnemyCardPreviewUI Instance { get; private set; }

    [Header("Referencias de UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI headerText;
    [SerializeField] private CardUI previewCardUI;

    [Header("Tiempos")]
    [SerializeField] private float defaultDuration = 1.15f;
    [SerializeField] private float fadeDuration = 0.2f;

    private Coroutine activeRoutine;

    private void Awake()
    {
        Instance = this;

        if (previewCardUI != null)
        {
            previewCardUI.SetPreviewMode(true);
            CardMovement cardMovement = previewCardUI.GetComponent<CardMovement>();
            if (cardMovement != null)
                cardMovement.enabled = false;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public static IEnumerator ShowCardRoutine(CardSO card, string ownerName = "Rival", float duration = -1f)
    {
        if (card == null)
            yield break;

        if (Instance == null)
            Instance = FindAnyObjectByType<EnemyCardPreviewUI>(FindObjectsInactive.Include);

        if (Instance == null)
            yield break;

        yield return Instance.PlayPreviewRoutine(card, ownerName, duration);
    }

    public void ShowCard(CardSO card, string ownerName = "Rival", float duration = -1f)
    {
        if (card == null)
            return;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        if (gameObject.activeInHierarchy)
            activeRoutine = StartCoroutine(PlayPreviewRoutine(card, ownerName, duration));
    }

    private IEnumerator PlayPreviewRoutine(CardSO card, string ownerName, float duration)
    {
        if (panelRoot != null)
            panelRoot.SetActive(true);

        if (headerText != null)
            headerText.text = $"{ownerName} juega:";

        if (previewCardUI != null)
        {
            previewCardUI.SetPreviewMode(true);
            previewCardUI.LoadCard(card);
        }

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        float hold = duration > 0f ? duration : defaultDuration;
        yield return new WaitForSeconds(hold);

        if (canvasGroup != null && fadeDuration > 0.01f)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.deltaTime;
                canvasGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeDuration);
                yield return null;
            }
            canvasGroup.alpha = 0f;
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);

        activeRoutine = null;
    }
}
