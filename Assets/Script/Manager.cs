using UnityEngine;

public class Manager : MonoBehaviour
{
    public static Manager Instance;

    [SerializeField] GameObject Comandante_1;
    [SerializeField] GameObject Comandante_2;

    public PlayerResources player;

    public IAEnemy iAEnemy;
    public PlayerResources enemy;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (GridControler.Instance == null)
        {
            Debug.LogError("Manager: No se encontró GridControler.Instance en la escena.");
            return;
        }

        GridControler.Instance.DashboardGenerator();

        CommanderSO selectedCommander = PlayerCollectionService.GetSelectedCommander();
        GameObject playerCommanderPrefab = selectedCommander != null && selectedCommander.commanderPrefab != null
            ? selectedCommander.commanderPrefab
            : Comandante_1;

        if (player != null)
            player.activeCommanderData = selectedCommander;

        if (!GridControler.Instance.AddObjectToGrid(playerCommanderPrefab, new Vector2Int(0, 0), player))
        {
            Debug.LogError("Manager: No se pudo instanciar Comandante del jugador en (0, 0).");
        }

        Vector2Int enemySpawn = new Vector2Int(
            Mathf.Min(4, GridControler.Instance.width - 1),
            Mathf.Min(4, GridControler.Instance.height - 1)
        );

        if (!GridControler.Instance.AddObjectToGrid(Comandante_2, enemySpawn, enemy))
        {
            Debug.LogError($"Manager: No se pudo instanciar Comandante_2 en {enemySpawn}.");
        }

        if (iAEnemy != null && iAEnemy.deckManager != null)
        {
            iAEnemy.InitPlayer(iAEnemy.deckManager.allCards);
        }
    }
}
