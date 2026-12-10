using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controla la navegación del Menú Principal, la selección de mazo y la guía rápida.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Escena de batalla")]
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Botones principales")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private Button playButton;
    [SerializeField] private Button chooseDeckButton;
    [SerializeField] private Button howToPlayButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private TextMeshProUGUI selectedDeckLabel;

    [Header("Panel de Selección de Mazo")]
    [SerializeField] private GameObject deckModalPanel;
    [SerializeField] private Button closeDeckModalButton;
    [SerializeField] private Button viewDeckContentsButton;
    [SerializeField] private Button playWithDeckButton;
    [SerializeField] private DeckViewerUI deckViewerUI;
    [SerializeField] private List<DeckPresetSO> deckPresets = new List<DeckPresetSO>();
    [SerializeField] private List<Button> deckOptionButtons = new List<Button>();
    [SerializeField] private List<Image> deckHighlightFrames = new List<Image>();

    [Header("Panel Cómo Jugar")]
    [SerializeField] private GameObject howToPlayPanel;
    [SerializeField] private Button closeHowToPlayButton;

    [Header("Transición")]
    [SerializeField] private Image fadeOverlay;
    [SerializeField] private float fadeDuration = 0.25f;

    private int selectedDeckIndex;
    private bool isTransitioning;

    private void Awake()
    {
        Time.timeScale = 1f;
        EnsureDeckPresetsLoaded();

        if (playButton != null)
            playButton.onClick.AddListener(OnPlayClicked);

        if (chooseDeckButton != null)
            chooseDeckButton.onClick.AddListener(OpenDeckModal);

        if (howToPlayButton != null)
            howToPlayButton.onClick.AddListener(OpenHowToPlayModal);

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
        {
            loaded.AddRange(Resources.LoadAll<DeckPresetSO>("Decks"));
        }

        if (loaded.Count > 0)
        {
            deckPresets = loaded;
        }
    }

    private void Start()
    {
        CloseAllModals();

        if (fadeOverlay != null)
        {
            fadeOverlay.gameObject.SetActive(true);
            StartCoroutine(FadeFromBlack());
        }

        if (deckPresets.Count > 0)
        {
            int initialIndex = 0;
            if (SelectedDeckSession.HasSelection)
            {
                int saved = deckPresets.FindIndex(d => d != null && d.deckName == SelectedDeckSession.SelectedDeckName);
                if (saved >= 0) initialIndex = saved;
            }
            SelectDeck(initialIndex);
        }
    }

    public void SelectDeck(int index)
    {
        if (index < 0 || index >= deckPresets.Count || deckPresets[index] == null)
            return;

        selectedDeckIndex = index;
        DeckPresetSO preset = deckPresets[index];
        SelectedDeckSession.SetDeck(preset);

        if (selectedDeckLabel != null)
            selectedDeckLabel.text = $"Mazo activo: {preset.deckName}";

        for (int i = 0; i < deckHighlightFrames.Count; i++)
        {
            if (deckHighlightFrames[i] == null) continue;
            bool isSelected = i == index;
            deckHighlightFrames[i].color = isSelected
                ? new Color(1f, 0.86f, 0.40f, 1f)
                : new Color(0.42f, 0.36f, 0.30f, 0.65f);

            if (i < deckOptionButtons.Count && deckOptionButtons[i] != null && deckOptionButtons[i].targetGraphic != null)
            {
                deckOptionButtons[i].targetGraphic.color = isSelected
                    ? new Color(0.24f, 0.19f, 0.18f, 1f)
                    : new Color(0.13f, 0.11f, 0.12f, 1f);
            }
        }
    }

    public void OpenDeckModal()
    {
        CloseAllModals();
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);
        if (deckModalPanel != null)
            deckModalPanel.SetActive(true);
    }

    public void OpenDeckContentsViewer()
    {
        if (deckViewerUI == null || deckPresets == null || deckPresets.Count == 0)
            return;

        int idx = Mathf.Clamp(selectedDeckIndex, 0, deckPresets.Count - 1);
        DeckPresetSO preset = deckPresets[idx];
        if (preset == null)
            return;

        if (deckModalPanel != null)
            deckModalPanel.SetActive(false);

        deckViewerUI.OpenPreset(preset, () =>
        {
            if (deckModalPanel != null)
                deckModalPanel.SetActive(true);
        });
    }

    public void OpenHowToPlayModal()
    {
        CloseAllModals();
        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);
        if (howToPlayPanel != null)
            howToPlayPanel.SetActive(true);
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

    public void OnPlayClicked()
    {
        if (isTransitioning)
            return;

        if (deckPresets.Count > 0 && selectedDeckIndex >= 0 && selectedDeckIndex < deckPresets.Count)
        {
            SelectedDeckSession.SetDeck(deckPresets[selectedDeckIndex]);
        }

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
