using TMPro;
using UnityEngine;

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

    public bool IsGameOver { get; private set; }
    public Owner? Winner { get; private set; }

    void Awake()
    {
        Instance = this;

        if (drawPileManager == null)
            drawPileManager = FindAnyObjectByType<DrawPileManager>();

        if (handManager == null)
            handManager = FindAnyObjectByType<HandManager>();
    }

    private void Start()
    {
        StartPlayerTurn();
    }

    void Update()
    {
        if (IsGameOver)
            return;

        // Solo descontar tiempo durante el turno del jugador.
        if (currentTurn == TurnState.PlayerTurn)
        {
            turnTimer -= Time.deltaTime;

            if (textTiempoTurn != null)
                textTiempoTurn.text = Mathf.Max(0f, turnTimer).ToString("F0");

            if (turnTimer <= 0f)
            {
                EndPlayerTurn();
            }
        }
    }

    public void EndPlayerTurn()
    {
        if (IsGameOver || currentTurn != TurnState.PlayerTurn)
            return;

        if (player != null)
            player.EndTurn();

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

        ReducePetrificationForOwner(player);
        ReducePetrificationForOwner(enemy);

        if (!IsGameOver)
        {
            StartPlayerTurn();
        }
    }

    private void ReducePetrificationForOwner(PlayerResources resources)
    {
        if (resources == null)
            return;

        resources.units.RemoveAll(unit => unit == null);

        foreach (GameObject unitObj in resources.units)
        {
            if (unitObj == null) continue;

            Unit unit = unitObj.GetComponent<Unit>();
            if (unit != null)
                unit.ReducePetrification();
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
            BattleLogUI.Log($"— Turno {player.turnNumber}: Tu turno —", BattleLogUI.LogCategory.Player);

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
            BattleLogUI.Log($"— Turno {enemy.turnNumber}: Turno del rival —", BattleLogUI.LogCategory.Enemy);
        }

        turnTimer = turnDuration;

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
    }
}