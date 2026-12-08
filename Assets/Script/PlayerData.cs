using UnityEngine;
using TMPro;

public class PlayerData : MonoBehaviour
{
    public static PlayerData Instance { get; private set; }

    public TextMeshProUGUI textPoint;
    public TextMeshProUGUI textLifeComander;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (Manager.Instance == null || Manager.Instance.player == null)
            return;

        if (textPoint != null)
        {
            textPoint.text = Manager.Instance.player.currentPoints.ToString();
        }

        if (textLifeComander != null)
        {
            Unit commander = Manager.Instance.player.GetCommanderUnit();
            textLifeComander.text = commander != null ? commander.health.ToString() : "0";
        }
    }
}
