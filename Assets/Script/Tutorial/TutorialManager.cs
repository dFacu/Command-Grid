using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Guía interactiva de 4 pasos dentro de la partida cuando el jugador elige "Tutorial".
/// Pausa el reloj, prepara una mano didáctica y permite saltar o continuar jugando al finalizar.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    private enum TutorialStep
    {
        MoveCommander = 0,
        SummonUnit = 1,
        AttackEnemy = 2,
        EndTurn = 3,
        Completed = 4
    }

    [Header("Referencias de UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TextMeshProUGUI stepBadgeText;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI instructionText;
    [SerializeField] private Button skipButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private GameObject skipButtonObject;
    [SerializeField] private GameObject continueButtonObject;

    [Header("Cartas fijas del Tutorial")]
    [SerializeField] private CardSO unitCard;
    [SerializeField] private CardSO attackCard;
    [SerializeField] private CardSO zoneCard;
    [SerializeField] private CardSO healCard;

    private TutorialStep currentStep = TutorialStep.MoveCommander;
    private bool tutorialActive;
    private int initialEnemyHealth;
    private Unit enemyCommander;

    private void Awake()
    {
        if (skipButton != null)
            skipButton.onClick.AddListener(SkipTutorial);

        if (continueButton != null)
            continueButton.onClick.AddListener(FinishAndKeepPlaying);
    }

    private void Start()
    {
        if (!SelectedDeckSession.IsTutorialMode)
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);

            tutorialActive = false;
            return;
        }

        StartCoroutine(InitializeTutorialRoutine());
    }

    private IEnumerator InitializeTutorialRoutine()
    {
        // Esperar 1 frame para que Manager y DeckManager terminen su Start.
        yield return null;

        if (Manager.Instance == null || Manager.Instance.player == null || Manager.Instance.enemy == null)
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            yield break;
        }

        tutorialActive = true;

        if (TurnManager.Instance != null)
            TurnManager.Instance.SetTutorialPauseTimer(true);

        PlayerResources player = Manager.Instance.player;
        player.maxPoints = Mathf.Max(5, player.maxPoints);
        player.currentPoints = 5;

        // Cargar cartas fijas si no se asignaron en Inspector.
        if (unitCard == null) unitCard = Resources.Load<CardSO>("Cards/Invocacion/Heraldo del Vacío");
        if (attackCard == null) attackCard = Resources.Load<CardSO>("Cards/Ataques/Directo/Halcón Rojo");
        if (zoneCard == null) zoneCard = Resources.Load<CardSO>("Cards/Zonas/Dominio de las Cenizas");
        if (healCard == null) healCard = Resources.Load<CardSO>("Cards/Efectos/Regeneración Celular");

        // Preparar mano guiada limpia.
        HandManager hand = FindAnyObjectByType<HandManager>();
        if (hand != null)
        {
            foreach (GameObject cardObj in hand.cardsInHand)
            {
                if (cardObj != null) Destroy(cardObj);
            }
            hand.cardsInHand.Clear();

            if (unitCard != null) hand.AddCardToHand(unitCard);
            if (attackCard != null) hand.AddCardToHand(attackCard);
            if (zoneCard != null) hand.AddCardToHand(zoneCard);
            if (healCard != null) hand.AddCardToHand(healCard);
        }

        // Acercar ligeramente al Comandante rival para que el ataque tutorial quede al alcance enseguida.
        enemyCommander = Manager.Instance.enemy.GetCommanderUnit();
        if (enemyCommander != null)
        {
            Vector2Int targetPos = new Vector2Int(2, 1);
            if (GridControler.Instance != null)
            {
                TileClick dest = GridControler.Instance.GetTile(targetPos);
                if (dest != null && dest.IsFree())
                {
                    GridControler.Instance.MoveUnitOnGrid(enemyCommander, enemyCommander.currentCell, targetPos);
                    enemyCommander.currentCell = targetPos;
                    enemyCommander.transform.position = new Vector3(targetPos.x, 0.5f, targetPos.y);
                }
            }
            initialEnemyHealth = enemyCommander.health;
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);

        SetStep(TutorialStep.MoveCommander);
    }

    private void Update()
    {
        if (!tutorialActive || Manager.Instance == null || Manager.Instance.player == null)
            return;

        if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
        {
            SkipTutorial();
            return;
        }

        PlayerResources player = Manager.Instance.player;
        Unit commander = player.GetCommanderUnit();

        switch (currentStep)
        {
            case TutorialStep.MoveCommander:
                if (commander != null && commander.hasMovedThisTurn)
                {
                    SetStep(TutorialStep.SummonUnit);
                }
                break;

            case TutorialStep.SummonUnit:
                if (player.currentPoints < 2)
                    player.currentPoints = 2;

                if (player.units.Count >= 2)
                {
                    if (player.currentPoints < 3)
                        player.currentPoints = 3;
                    SetStep(TutorialStep.AttackEnemy);
                }
                break;

            case TutorialStep.AttackEnemy:
                if (enemyCommander == null || enemyCommander.health < initialEnemyHealth)
                {
                    SetStep(TutorialStep.EndTurn);
                }
                break;

            case TutorialStep.EndTurn:
                if (TurnManager.Instance != null && TurnManager.Instance.currentTurn == TurnManager.TurnState.EnemyTurn)
                {
                    SetStep(TutorialStep.Completed);
                }
                break;
        }
    }

    private void SetStep(TutorialStep step)
    {
        currentStep = step;

        bool isDone = step == TutorialStep.Completed;
        if (skipButtonObject != null) skipButtonObject.SetActive(!isDone);
        if (continueButtonObject != null) continueButtonObject.SetActive(isDone);

        switch (step)
        {
            case TutorialStep.MoveCommander:
                UpdateBanner("PASO 1 / 4", "Seleccioná y mové tu Comandante",
                    "Hacé clic sobre tu Comandante en (0,0) y luego en una casilla verde para desplazarte.");
                break;

            case TutorialStep.SummonUnit:
                UpdateBanner("PASO 2 / 4", "Invocá un Aliado",
                    "Arrastrá 'Heraldo del Vacío' hacia una casilla iluminada cerca tuyo o en tus 2 primeras columnas.");
                break;

            case TutorialStep.AttackEnemy:
                UpdateBanner("PASO 3 / 4", "Lanzá un Ataque",
                    "Elegí tu Comandante o Heraldo y arrastrá 'Halcón Rojo' sobre el Comandante rival.");
                break;

            case TutorialStep.EndTurn:
                UpdateBanner("PASO 4 / 4", "Zonas y Fin de Turno",
                    "Podés colocar 'Dominio de las Cenizas' o presionar 'Finalizar Turno' para ver el turno rival.");
                break;

            case TutorialStep.Completed:
                UpdateBanner("COMPLETADO", "¡Ya dominás lo básico!",
                    "Presioná 'Seguir Jugando' para continuar esta partida con reglas normales o salí desde Pausa.");
                break;
        }
    }

    private void UpdateBanner(string badge, string title, string instruction)
    {
        if (stepBadgeText != null) stepBadgeText.text = badge;
        if (titleText != null) titleText.text = title;
        if (instructionText != null) instructionText.text = instruction;
    }

    public void FinishAndKeepPlaying()
    {
        SkipTutorial();
    }

    public void SkipTutorial()
    {
        tutorialActive = false;
        SelectedDeckSession.SetTutorialMode(false);

        if (TurnManager.Instance != null)
            TurnManager.Instance.SetTutorialPauseTimer(false);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }
}
