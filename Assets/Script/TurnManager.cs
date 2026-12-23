using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance;

    public enum TurnState { PlayerTurn, EnemyTurn }
    public TurnState currentTurn = TurnState.PlayerTurn;

    public float turnDuration = 30f;
    private float turnTimer;

    public PlayerResources player;
    public PlayerResources enemy;

    public TextMeshProUGUI textTurn;
    public TextMeshProUGUI textTiempoTurn;
    public GameObject button;

    [Header("Robo de cartas automático")]
    [SerializeField] private bool drawCardOnPlayerTurnStart = true;
    [SerializeField] private DrawPileManager drawPileManager;
    [SerializeField] private HandManager handManager;

    [Header("Panel de Fin de Partida")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI gameOverTitleText;
    [SerializeField] private TextMeshProUGUI gameOverSubtitleText;
    [SerializeField] private TextMeshProUGUI gameOverStatsText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Menú de Pausa")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button pauseRestartButton;
    [SerializeField] private Button pauseMainMenuButton;

    public bool IsGameOver { get; private set; }
    public bool IsPaused { get; private set; }
    public bool IsTimerPaused { get; private set; }
    public Owner? Winner { get; private set; }
    private int lastTimerBeepSecond = -1;

    public void SetTutorialPauseTimer(bool paused)
    {
        IsTimerPaused = paused;
        if (paused && textTiempoTurn != null && currentTurn == TurnState.PlayerTurn)
            textTiempoTurn.text = "Libre";
    }

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        IsPaused = false;

        if (drawPileManager == null)
            drawPileManager = FindAnyObjectByType<DrawPileManager>();

        if (handManager == null)
            handManager = FindAnyObjectByType<HandManager>();

        if (gameOverPanel != null)
            gameOverPanel.SetActive(false);

        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(OnPrimaryEndButtonClicked);

        if (mainMenuButton != null)
            mainMenuButton.onClick.AddListener(GoToMainMenu);

        if (pauseButton != null)
            pauseButton.onClick.AddListener(TogglePause);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (pauseRestartButton != null)
            pauseRestartButton.onClick.AddListener(RestartMatch);

        if (pauseMainMenuButton != null)
            pauseMainMenuButton.onClick.AddListener(GoToMainMenu);
    }

    private void Start()
    {
        StartPlayerTurn();
    }

    void Update()
    {
        if (IsGameOver)
            return;

        if (GameInput.WasEscapePressedThisFrame)
        {
            TogglePause();
            return;
        }

        if (IsPaused)
            return;

        // Solo descontar tiempo durante el turno del jugador.
        if (currentTurn == TurnState.PlayerTurn && !IsTimerPaused)
        {
            turnTimer -= Time.deltaTime;

            if (textTiempoTurn != null)
                textTiempoTurn.text = Mathf.Max(0f, turnTimer).ToString("F0");

            int sec = Mathf.CeilToInt(turnTimer);
            if (sec <= 5 && sec >= 1 && sec != lastTimerBeepSecond)
            {
                lastTimerBeepSecond = sec;
                AudioManager.Play(AudioManager.SfxType.TimerWarn, 0.7f);
            }

            if (turnTimer <= 0f)
            {
                EndPlayerTurn();
            }
        }
        else if (currentTurn == TurnState.PlayerTurn && IsTimerPaused && textTiempoTurn != null)
        {
            textTiempoTurn.text = "Libre";
        }
    }

    public void EndPlayerTurn()
    {
        if (IsGameOver || IsPaused || currentTurn != TurnState.PlayerTurn)
            return;

        if (player != null)
            player.EndTurn();

        AudioManager.Play(AudioManager.SfxType.TurnEnd);
        StartEnemyTurn();
    }

    public void EndEnemyTurn()
    {
        if (IsGameOver || currentTurn != TurnState.EnemyTurn)
            return;

        if (enemy != null)
            enemy.EndTurn();

        // Reducir la duración de las zonas activas.
        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone != null)
                zone.EndTurn();
        }

        ProcessEndRoundUnitEffects(player);
        ProcessEndRoundUnitEffects(enemy);

        if (!IsGameOver)
        {
            StartPlayerTurn();
        }
    }

    private void ProcessEndRoundUnitEffects(PlayerResources resources)
    {
        if (resources == null)
            return;

        resources.units.RemoveAll(unit => unit == null);
        System.Collections.Generic.List<GameObject> snapshot = new System.Collections.Generic.List<GameObject>(resources.units);

        foreach (GameObject unitObj in snapshot)
        {
            if (unitObj == null) continue;

            Unit unit = unitObj.GetComponent<Unit>();
            if (unit == null) continue;

            unit.ReducePetrification();
            unit.ReduceBulwark();
            unit.AdvanceAscensionTurn();
        }
    }

    void StartPlayerTurn()
    {
        if (IsGameOver)
            return;

        currentTurn = TurnState.PlayerTurn;

        if (textTurn != null)
            textTurn.text = "Tu Turno";

        if (button != null)
            button.SetActive(true);

        if (player != null)
        {
            player.StartTurn(true);
            CardElementalEffects.ProcessTurnStartBurn(player);
            EffectZone.ApplyStartTurnZoneDamage(player);
            BattleLogUI.Log($"— Turno {player.turnNumber}: Tu turno —", BattleLogUI.LogCategory.Player);

            if (player.selectedUnit == null)
            {
                Unit cmd = player.GetCommanderUnit();
                if (cmd != null)
                    player.SelectUnit(cmd);
            }

            // A partir del turno 2, robar 1 carta al comenzar el turno del jugador.
            if (drawCardOnPlayerTurnStart &&
                player.turnNumber > 1 &&
                drawPileManager != null &&
                handManager != null)
            {
                drawPileManager.DrawCard(handManager);
            }
        }

        turnTimer = turnDuration;
        lastTimerBeepSecond = -1;
        GridCellHighlighter.RefreshBoardVisuals();

        if (BoardCameraController.Instance != null)
            BoardCameraController.Instance.ResetToPlayerSide();
    }

    public void StartEnemyTurn()
    {
        if (IsGameOver)
            return;

        currentTurn = TurnState.EnemyTurn;

        if (textTurn != null)
            textTurn.text = "Turno Del Oponente";

        if (textTiempoTurn != null)
            textTiempoTurn.text = "IA";

        if (button != null)
            button.SetActive(false);

        if (enemy != null)
        {
            enemy.StartTurn(false); // recursos del enemigo
            CardElementalEffects.ProcessTurnStartBurn(enemy);
            EffectZone.ApplyStartTurnZoneDamage(enemy);
            BattleLogUI.Log($"— Turno {enemy.turnNumber}: Turno del rival —", BattleLogUI.LogCategory.Enemy);
        }

        turnTimer = turnDuration;
        GridCellHighlighter.RefreshBoardVisuals();

        if (IAEnemy.Instance != null)
            IAEnemy.Instance.PlayTurn(); // IA arranca su lógica
    }

    public void NotifyCommanderDefeated(PlayerResources defeatedOwner)
    {
        if (IsGameOver || defeatedOwner == null)
            return;

        IsGameOver = true;
        Winner = defeatedOwner.ownerType == Owner.Player ? Owner.AI : Owner.Player;

        if (IAEnemy.Instance != null)
            IAEnemy.Instance.StopAllCoroutines();

        if (button != null)
            button.SetActive(false);

        if (textTurn != null)
            textTurn.text = Winner == Owner.Player ? "¡Victoria!" : "Derrota...";

        if (textTiempoTurn != null)
            textTiempoTurn.text = "Fin";

        Debug.Log($"Fin de la partida. Ganador: {Winner}");
        BattleLogUI.Log(
            Winner == Owner.Player
                ? "¡Victoria! Comandante rival derrotado."
                : "Derrota: tu Comandante ha caído.",
            BattleLogUI.LogCategory.System
        );

        ShowGameOverPanel();
        AudioManager.Play(Winner == Owner.Player ? AudioManager.SfxType.Victory : AudioManager.SfxType.Defeat);
    }

    private void ShowGameOverPanel()
    {
        if (gameOverPanel == null)
            return;

        bool playerWon = Winner == Owner.Player;
        int turnsPlayed = player != null ? Mathf.Max(1, player.turnNumber) : 1;

        bool isTower = GameModeSession.CurrentMode == GameModeType.Tower && !SelectedDeckSession.IsTutorialMode;
        TMP_Text primaryBtnLabel = playAgainButton != null ? playAgainButton.GetComponentInChildren<TMP_Text>(true) : null;

        if (isTower)
        {
            int floor = GameModeSession.CurrentFloor;
            string diffLabel = GameModeSession.GetDifficultyLabel(GameModeSession.CurrentDifficulty);

            if (playerWon)
            {
                Unit pCmd = player != null ? player.GetCommanderUnit() : null;
                int remHp = pCmd != null ? Mathf.Max(1, pCmd.health) : 1;
                int maxHp = pCmd != null ? Mathf.Max(remHp, pCmd.maxHealth) : 15;

                GameModeSession.CompleteCurrentTowerFloor(remHp, maxHp, out int nextHp, out int coins);
                int best = TowerProgressService.GetBestFloor(GameModeSession.CurrentDifficulty);

                if (gameOverTitleText != null)
                {
                    gameOverTitleText.text = $"¡PISO {floor} SUPERADO!";
                    gameOverTitleText.color = new Color(0.96f, 0.81f, 0.42f, 1f);
                }
                if (gameOverSubtitleText != null)
                {
                    gameOverSubtitleText.text = $"Venciste a {GameModeSession.CurrentTowerEnemyName}. Descanso: +{GameModeSession.SurvivalHealBetweenFloors} HP ({remHp} → {nextHp}/{maxHp} HP).";
                }
                if (gameOverStatsText != null)
                {
                    gameOverStatsText.text = $"+{coins} Monedas (Total: {TowerProgressService.GetCoins()})  •  Récord {diffLabel}: Piso {best}";
                }
                if (primaryBtnLabel != null)
                    primaryBtnLabel.text = $"Siguiente Piso ({floor + 1})";
            }
            else
            {
                int best = TowerProgressService.GetBestFloor(GameModeSession.CurrentDifficulty);
                if (gameOverTitleText != null)
                {
                    gameOverTitleText.text = $"CAÍSTE EN EL PISO {floor}";
                    gameOverTitleText.color = new Color(0.92f, 0.38f, 0.42f, 1f);
                }
                if (gameOverSubtitleText != null)
                {
                    gameOverSubtitleText.text = $"Tu ascenso cayó ante {GameModeSession.CurrentTowerEnemyName}.";
                }
                if (gameOverStatsText != null)
                {
                    gameOverStatsText.text = $"Pisos completados: {Mathf.Max(0, floor - 1)}  •  Récord {diffLabel}: Piso {best}";
                }
                if (primaryBtnLabel != null)
                    primaryBtnLabel.text = "Reintentar (Piso 1)";
            }

            gameOverPanel.SetActive(true);
            return;
        }

        if (primaryBtnLabel != null)
            primaryBtnLabel.text = "Jugar de nuevo";

        if (gameOverTitleText != null)
        {
            gameOverTitleText.text = playerWon ? "¡VICTORIA!" : "DERROTA";
            gameOverTitleText.color = playerWon
                ? new Color(0.96f, 0.81f, 0.42f, 1f)
                : new Color(0.92f, 0.38f, 0.42f, 1f);
        }

        if (gameOverSubtitleText != null)
        {
            gameOverSubtitleText.text = playerWon
                ? "El Comandante rival ha caído en combate."
                : "Tu Comandante fue derrotado en el tablero.";
        }

        if (gameOverStatsText != null)
        {
            gameOverStatsText.text = $"Turnos jugados: {turnsPlayed}";
        }

        gameOverPanel.SetActive(true);
    }

    /// <summary>Avanza al siguiente piso en modo Torre (o reinicia desde Piso 1 si perdió), o reinicia en Partida Rápida.</summary>
    public void OnPrimaryEndButtonClicked()
    {
        if (GameModeSession.CurrentMode == GameModeType.Tower && !SelectedDeckSession.IsTutorialMode)
        {
            if (Winner == Owner.Player)
                GameModeSession.AdvanceFloor();
            else
                GameModeSession.StartTower(GameModeSession.CurrentDifficulty, 1);
        }

        RestartMatch();
    }

    public void RestartMatch()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void TogglePause()
    {
        if (IsGameOver)
            return;

        if (IsPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (IsGameOver || IsPaused)
            return;

        AudioManager.Play(AudioManager.SfxType.Hover, 0.75f);
        IsPaused = true;
        Time.timeScale = 0f;

        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!IsPaused)
            return;

        AudioManager.Play(AudioManager.SfxType.Hover, 0.75f);
        IsPaused = false;
        Time.timeScale = 1f;

        if (pausePanel != null)
            pausePanel.SetActive(false);
    }
}