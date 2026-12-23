using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Inicializa el tablero y delega la configuración de Comandantes e IA al controlador de modo de partida.
/// </summary>
public class Manager : MonoBehaviour
{
    public static Manager Instance;

    [SerializeField] private GameObject Comandante_1;
    [SerializeField] private GameObject Comandante_2;

    public PlayerResources player;
    public IAEnemy iAEnemy;
    public PlayerResources enemy;

    [Header("HUD de Comandantes (Avatares y Nombre Rival)")]
    public Image playerAvatarImage;
    public Image enemyAvatarImage;
    public TMP_Text enemyNameHudText;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (GridControler.Instance == null)
        {
            Debug.LogError("Manager: No se encontró GridControler.Instance en la escena.");
            return;
        }

        GridControler.Instance.DashboardGenerator();
        TowerMatchController.ConfigureMatch(this, Comandante_1, Comandante_2);
    }
}
