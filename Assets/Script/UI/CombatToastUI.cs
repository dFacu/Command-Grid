using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra avisos breves en pantalla cuando una acción de combate es inválida o requiere un paso adicional.
/// </summary>
public class CombatToastUI : MonoBehaviour
{
    public static CombatToastUI Instance { get; private set; }

    [Header("Referencias de UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image borderImage;
    [SerializeField] private TextMeshProUGUI messageText;

    [Header("Estética y tiempos")]
    [SerializeField] private float displayDuration = 1.55f;
    [SerializeField] private float fadeDuration = 0.25f;
    [SerializeField] private Color warningBgColor = new Color(0.22f, 0.08f, 0.10f, 0.94f);
    [SerializeField] private Color warningBorderColor = new Color(0.90f, 0.42f, 0.36f, 1f);
    [SerializeField] private Color warningTextColor = new Color(0.99f, 0.90f, 0.86f, 1f);
    [SerializeField] private Color infoBgColor = new Color(0.10f, 0.13f, 0.18f, 0.94f);
    [SerializeField] private Color infoBorderColor = new Color(0.84f, 0.70f, 0.44f, 1f);
    [SerializeField] private Color infoTextColor = new Color(0.97f, 0.93f, 0.84f, 1f);

    private Coroutine activeRoutine;

    private void Awake()
    {
        Instance = this;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public static void Show(string message, bool isWarning = true)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        if (Instance == null)
            Instance = FindAnyObjectByType<CombatToastUI>(FindObjectsInactive.Include);

        if (Instance == null)
            return;

        Instance.ShowToast(message, isWarning);
    }

    public void ShowToast(string message, bool isWarning = true)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        if (isWarning)
            AudioManager.Play(AudioManager.SfxType.Error, 0.65f);

        if (panelRoot != null)
            panelRoot.SetActive(true);

        if (messageText != null)
        {
            messageText.text = message;
            messageText.color = isWarning ? warningTextColor : infoTextColor;
        }

        if (backgroundImage != null)
            backgroundImage.color = isWarning ? warningBgColor : infoBgColor;

        if (borderImage != null)
            borderImage.color = isWarning ? warningBorderColor : infoBorderColor;

        if (activeRoutine != null)
            StopCoroutine(activeRoutine);

        if (gameObject.activeInHierarchy)
            activeRoutine = StartCoroutine(ToastRoutine());
    }

    private IEnumerator ToastRoutine()
    {
        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, displayDuration));

        if (canvasGroup != null && fadeDuration > 0.01f)
        {
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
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
