using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controla el Menú Principal, la combinación de 2 estilos distintos de mazo y el acceso al Tutorial.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Escena de batalla")]
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Botones principales")]
    [SerializeField] private GameObject mainMenuPanel;
    //[SerializeField] private Button playButton;
    [SerializeField] private Button chooseDeckButton;
    [SerializeField] private Button tutorialButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TextMeshProUGUI selectedDeckLabel;

    [Header("Panel de Selección de Mazo (2 estilos)")]
    [SerializeField] private GameObject deckModalPanel;
    [SerializeField] private Button closeDeckModalButton;
    [SerializeField] private Button viewDeckContentsButton;
    [SerializeField] private Button playWithDeckButton;
    [SerializeField] private TextMeshProUGUI deckModalSubtitle;
    [SerializeField] private DeckViewerUI deckViewerUI;
    [SerializeField] private List<DeckPresetSO> deckPresets = new List<DeckPresetSO>();
    [SerializeField] private List<Button> deckOptionButtons = new List<Button>();
    [SerializeField] private List<Image> deckHighlightFrames = new List<Image>();

    [Header("Panel Cómo Jugar (opcional/legado)")]
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private Button closeHowToPlayButton;

    [Header("Transición")]
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private float fadeDuration = 0.25f;

    private int primaryDeckIndex = 0;
    private int secondaryDeckIndex = 1;
    private bool isTransitioning;

    private void Awake()
    {
        Time.timeScale = 1f;
        PlayerCollectionService.EnsureWelcomeGiftGranted();
        EnsureDeckPresetsLoaded();

        if (chooseDeckButton != null)
            chooseDeckButton.onClick.AddListener(OpenDeckModal);

        if (tutorialButton != null)
            tutorialButton.onClick.AddListener(OnStartTutorialClicked);

        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuitClicked);

        if (closeDeckModalButton != null)
            closeDeckModalButton.onClick.AddListener(CloseAllModals);

        if (viewDeckContentsButton != null)
            viewDeckContentsButton.onClick.AddListener(OpenDeckContentsViewer);

        if (playWithDeckButton != null)
            playWithDeckButton.onClick.AddListener(OnPlayClicked);

        if (closeHowToPlayButton != null)
            closeHowToPlayButton.onClick.AddListener(CloseAllModals);

        for (int i = 0; i < deckOptionButtons.Count; i++)
        {
            int index = i;
            if (deckOptionButtons[i] != null)
                deckOptionButtons[i].onClick.AddListener(() => SelectDeck(index));
        }
    }

    private void EnsureDeckPresetsLoaded()
    {
        bool needsLoad = deckPresets == null || deckPresets.Count == 0 || deckPresets.Exists(p => p == null);
        if (!needsLoad)
            return;

        string[] orderedPaths =
        {
            "Decks/Mazo_Kalyar_Agua",
            "Decks/Mazo_Orquestador_Todos",
            "Decks/Mazo_Sabio_Tierra",
            "Decks/Mazo_Heraldo_Fuego"
        };

        List<DeckPresetSO> loaded = new List<DeckPresetSO>();
        foreach (string path in orderedPaths)
        {
            DeckPresetSO preset = Resources.Load<DeckPresetSO>(path);
            if (preset != null)
                loaded.Add(preset);
        }

        if (loaded.Count == 0)
            loaded.AddRange(Resources.LoadAll<DeckPresetSO>("Decks"));

        if (loaded.Count > 0)
            deckPresets = loaded;
    }

    private void Start()
    {
        CloseAllModals();

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            StartCoroutine(FadeFromBlack());
        }

        if (CustomDeckService.HasCustomDeck)
        {
            List<CardSO> custom = CustomDeckService.LoadCustomDeck();
            if (custom != null && custom.Count > 0)
            {
                SelectedDeckSession.SetCustomDeck("Mazo Personalizado", custom);
                if (selectedDeckLabel != null)
                    selectedDeckLabel.text = $"Mazo: Personalizado ({custom.Count})";
                return;
            }
        }

        if (deckPresets.Count >= 2)
        {
            primaryDeckIndex = 0;
            secondaryDeckIndex = 1;

            if (!string.IsNullOrEmpty(SelectedDeckSession.PrimaryDeckName))
            {
                int pIdx = deckPresets.FindIndex(d => d != null && d.deckName == SelectedDeckSession.PrimaryDeckName);
                if (pIdx >= 0) primaryDeckIndex = pIdx;
            }

            if (!string.IsNullOrEmpty(SelectedDeckSession.SecondaryDeckName))
            {
                int sIdx = deckPresets.FindIndex(d => d != null && d.deckName == SelectedDeckSession.SecondaryDeckName);
                if (sIdx >= 0 && sIdx != primaryDeckIndex) secondaryDeckIndex = sIdx;
            }

            if (secondaryDeckIndex == primaryDeckIndex)
                secondaryDeckIndex = (primaryDeckIndex + 1) % deckPresets.Count;

            ApplyCombinedSelection();
        }
        else if (deckPresets.Count == 1)
        {
            primaryDeckIndex = 0;
            secondaryDeckIndex = 0;
            SelectedDeckSession.SetDeck(deckPresets[0]);
        }
    }

    /// <summary>
    /// Selecciona un estilo para la combinación de 2 estilos distintos (no permite repetir el mismo).
    /// </summary>
    public void SelectDeck(int index)
    {
        if (index < 0 || index >= deckPresets.Count || deckPresets[index] == null)
            return;

        AudioManager.Play(AudioManager.SfxType.Hover, 0.75f);

        if (deckPresets.Count < 2)
        {
            primaryDeckIndex = index;
            SelectedDeckSession.SetDeck(deckPresets[index]);
            RefreshSelectionVisuals();
            return;
        }

        // No permitir elegir dos veces el mismo mazo: rotar el par si se elige uno nuevo.
        if (index == primaryDeckIndex || index == secondaryDeckIndex)
        {
            // Intercambiar orden principal/secundario como feedback visual limpio sin duplicar.
            int tmp = primaryDeckIndex;
            primaryDeckIndex = secondaryDeckIndex;
            secondaryDeckIndex = tmp;
        }
        else
        {
            primaryDeckIndex = secondaryDeckIndex;
            secondaryDeckIndex = index;
        }

        ApplyCombinedSelection();
    }

    private void ApplyCombinedSelection()
    {
        if (deckPresets.Count < 2)
            return;

        DeckPresetSO first = deckPresets[primaryDeckIndex];
        DeckPresetSO second = deckPresets[secondaryDeckIndex];
        SelectedDeckSession.SetCombinedDecks(first, second);
        RefreshSelectionVisuals();
    }

    private void RefreshSelectionVisuals()
    {
        if (deckPresets.Count < 2)
            return;

        DeckPresetSO first = deckPresets[primaryDeckIndex];
        DeckPresetSO second = deckPresets[secondaryDeckIndex];
        int totalCount = SelectedDeckSession.SelectedCards != null ? SelectedDeckSession.SelectedCards.Count : 24;

        if (selectedDeckLabel != null)
            selectedDeckLabel.text = $"Mazo: {ShortName(first.deckName)} + {ShortName(second.deckName)} ({totalCount})";

        if (deckModalSubtitle != null)
            deckModalSubtitle.text = $"Elegí 2 estilos distintos  •  Activo: {first.deckName} + {second.deckName} ({totalCount} cartas)";

        for (int i = 0; i < deckHighlightFrames.Count; i++)
        {
            if (deckHighlightFrames[i] == null) continue;
            bool isFirst = i == primaryDeckIndex;
            bool isSecond = i == secondaryDeckIndex;
            bool isSelected = isFirst || isSecond;

            if (isFirst)
                deckHighlightFrames[i].color = new Color(1f, 0.86f, 0.40f, 1f);
            else if (isSecond)
                deckHighlightFrames[i].color = new Color(0.45f, 0.84f, 0.96f, 1f);
            else
                deckHighlightFrames[i].color = new Color(0.42f, 0.36f, 0.30f, 0.65f);

            if (i < deckOptionButtons.Count && deckOptionButtons[i] != null && deckOptionButtons[i].targetGraphic != null)
            {
                deckOptionButtons[i].targetGraphic.color = isSelected
                    ? new Color(0.24f, 0.19f, 0.18f, 1f)
                    : new Color(0.13f, 0.11f, 0.12f, 1f);
            }
        }
    }

    private static string ShortName(string full)
    {
        if (string.IsNullOrEmpty(full)) return "";
        return full
            .Replace("Marea de ", "")
            .Replace("Convergencia del ", "")
            .Replace("Bastión del ", "")
            .Replace("Cenizas del ", "");
    }

    public void OpenDeckModal()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.8f);
        if (deckModalPanel == null)
        {
            var builder = FindAnyObjectByType<DeckBuilderUI>(FindObjectsInactive.Include);
            if (builder != null)
            {
                builder.Open();
                return;
            }
        }
        CloseAllModals();
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);
        if (deckModalPanel != null)
            deckModalPanel.SetActive(true);

        RefreshSelectionVisuals();
    }

    public void OpenDeckContentsViewer()
    {
        if (deckViewerUI == null || deckPresets == null || deckPresets.Count < 2)
            return;

        AudioManager.Play(AudioManager.SfxType.Hover, 0.8f);

        DeckPresetSO first = deckPresets[Mathf.Clamp(primaryDeckIndex, 0, deckPresets.Count - 1)];
        DeckPresetSO second = deckPresets[Mathf.Clamp(secondaryDeckIndex, 0, deckPresets.Count - 1)];
        if (first == null || second == null)
            return;

        if (deckModalPanel != null)
            deckModalPanel.SetActive(false);

        deckViewerUI.OpenCombinedPresets(first, second, () =>
        {
            if (deckModalPanel != null)
                deckModalPanel.SetActive(true);
        });
    }

    public void OpenHowToPlayModal()
    {
        OnStartTutorialClicked();
    }

    public void OnStartTutorialClicked()
    {
        if (isTransitioning)
            return;

        AudioManager.Play(AudioManager.SfxType.CardPlay, 0.8f);

        if (deckPresets.Count >= 2)
            SelectedDeckSession.SetCombinedDecks(deckPresets[primaryDeckIndex], deckPresets[secondaryDeckIndex]);

        SelectedDeckSession.SetTutorialMode(true);
        StartCoroutine(LoadGameRoutine());
    }

    public void CloseAllModals()
    {
        if (deckViewerUI != null)
            deckViewerUI.HideImmediate();

        if (deckModalPanel != null)
            deckModalPanel.SetActive(false);

        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
    }

    /// <summary>Inicia la carga de la partida respetando el mazo personalizado o el combinado activo.</summary>
    public void OnPlayClicked()
    {
        if (isTransitioning)
            return;

        AudioManager.Play(AudioManager.SfxType.CardPlay, 0.85f);

        if (CustomDeckService.HasCustomDeck)
        {
            List<CardSO> custom = CustomDeckService.LoadCustomDeck();
            if (custom != null && custom.Count > 0)
                SelectedDeckSession.SetCustomDeck("Mazo Personalizado", custom);
        }
        else if (deckPresets.Count >= 2)
        {
            SelectedDeckSession.SetCombinedDecks(deckPresets[primaryDeckIndex], deckPresets[secondaryDeckIndex]);
        }
        else if (deckPresets.Count == 1)
        {
            SelectedDeckSession.SetDeck(deckPresets[0]);
        }

        SelectedDeckSession.SetTutorialMode(false);
        StartCoroutine(LoadGameRoutine());
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator LoadGameRoutine()
    {
        isTransitioning = true;

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            fadeOverlay.raycastTarget = true;

            float t = 0f;
            Color c = fadeOverlay.color;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                c.a = Mathf.Clamp01(t / Mathf.Max(0.01f, fadeDuration));
                fadeOverlay.color = c;
                yield return null;
            }
            c.a = 1f;
            fadeOverlay.color = c;
        }

        SceneManager.LoadScene(gameSceneName);
    }

    private IEnumerator FadeFromBlack()
    {
        fadeOverlay.raycastTarget = true;
        float t = fadeDuration;
        Color c = fadeOverlay.color;
        c.a = 1f;
        fadeOverlay.color = c;

        while (t > 0f)
        {
            t -= Time.unscaledDeltaTime;
            c.a = Mathf.Clamp01(t / Mathf.Max(0.01f, fadeDuration));
            fadeOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        fadeOverlay.color = c;
        fadeOverlay.raycastTarget = false;
    }
}
