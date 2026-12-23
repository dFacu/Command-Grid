using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controla el panel selector de modos al tocar "Jugar Partida" en el menú principal.
/// </summary>
public class ModeSelectorUI : MonoBehaviour
{
    [Header("Paneles y transición")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private MainMenuController mainMenuController;
    [SerializeField] private string gameSceneName = "SampleScene";

    [Header("Botones de modo")]
    [SerializeField] private Button quickMatchButton;
    [SerializeField] private Button towerButton;
    [SerializeField] private Button closeButton;

    [Header("Dificultades de la Torre (botones táctiles)")]
    [SerializeField] private List<Button> difficultyButtons = new List<Button>();
    [SerializeField] private List<Image> difficultyFrames = new List<Image>();
    [SerializeField] private TMP_Dropdown difficultyDropdown;
    [SerializeField] private TMP_Text bestFloorText;

    private TowerDifficulty selectedDifficulty = TowerDifficulty.Facil;

    private static readonly Color ActiveBgColor = new Color(0.55f, 0.22f, 0.18f, 1f);
    private static readonly Color InactiveBgColor = new Color(0.16f, 0.13f, 0.15f, 1f);
    private static readonly Color ActiveFrameColor = new Color(1f, 0.86f, 0.42f, 1f);
    private static readonly Color InactiveFrameColor = new Color(0.58f, 0.48f, 0.34f, 0.72f);

    private void Awake()
    {
        if (quickMatchButton != null)
            quickMatchButton.onClick.AddListener(OnQuickMatchClicked);

        if (towerButton != null)
            towerButton.onClick.AddListener(OnTowerClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        for (int i = 0; i < difficultyButtons.Count; i++)
        {
            int idx = i;
            if (difficultyButtons[i] != null)
                difficultyButtons[i].onClick.AddListener(() => SelectDifficulty(idx));
        }

        if (difficultyDropdown != null)
            difficultyDropdown.onValueChanged.AddListener(SelectDifficulty);
    }

    /// <summary>Abre el panel de selección de modos ocultando el panel principal del menú.</summary>
    public void Open()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.8f);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (panelRoot != null)
            panelRoot.SetActive(true);

        RefreshDifficultyVisuals();
    }

    /// <summary>Cierra el panel de modos y devuelve la vista al menú principal.</summary>
    public void Close()
    {
        AudioManager.Play(AudioManager.SfxType.Hover, 0.75f);

        if (panelRoot != null)
            panelRoot.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
    }

    /// <summary>Selecciona una de las cuatro dificultades de la Torre y actualiza el estado visual.</summary>
    public void SelectDifficulty(int index)
    {
        selectedDifficulty = (TowerDifficulty)Mathf.Clamp(index, 0, 3);
        AudioManager.Play(AudioManager.SfxType.Hover, 0.75f);
        RefreshDifficultyVisuals();
    }

    /// <summary>Inicia una Partida Rápida estándar usando la transición del menú.</summary>
    private void OnQuickMatchClicked()
    {
        GameModeSession.StartQuickMatch();
        LaunchBattle();
    }

    /// <summary>Inicia Batalla en la Torre en el piso 1 con la dificultad seleccionada.</summary>
    private void OnTowerClicked()
    {
        GameModeSession.StartTower(selectedDifficulty, 1);
        LaunchBattle();
    }

    /// <summary>Dispara el inicio de partida mediante MainMenuController o carga la escena directamente.</summary>
    private void LaunchBattle()
    {
        if (mainMenuController != null)
        {
            mainMenuController.OnPlayClicked();
            return;
        }

        AudioManager.Play(AudioManager.SfxType.CardPlay, 0.85f);
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>Actualiza el resaltado dorado de los botones de dificultad y la etiqueta de récord.</summary>
    private void RefreshDifficultyVisuals()
    {
        int activeIdx = (int)selectedDifficulty;

        for (int i = 0; i < difficultyButtons.Count; i++)
        {
            bool isSelected = i == activeIdx;

            if (difficultyButtons[i] != null && difficultyButtons[i].targetGraphic != null)
                difficultyButtons[i].targetGraphic.color = isSelected ? ActiveBgColor : InactiveBgColor;

            if (i < difficultyFrames.Count && difficultyFrames[i] != null)
                difficultyFrames[i].color = isSelected ? ActiveFrameColor : InactiveFrameColor;
        }

        if (bestFloorText != null)
        {
            int best = TowerProgressService.GetBestFloor(selectedDifficulty);
            string diffLabel = GetDifficultyDisplayName(selectedDifficulty);
            bestFloorText.text = $"Mejor marca en {diffLabel}: Piso {best}";
        }
    }

    /// <summary>Devuelve el nombre legible en español de la dificultad indicada.</summary>
    private static string GetDifficultyDisplayName(TowerDifficulty difficulty)
    {
        switch (difficulty)
        {
            case TowerDifficulty.Facil: return "Fácil";
            case TowerDifficulty.Medio: return "Medio";
            case TowerDifficulty.Dificil: return "Difícil";
            case TowerDifficulty.Hardcore: return "Hardcore";
            default: return "Fácil";
        }
    }
}
