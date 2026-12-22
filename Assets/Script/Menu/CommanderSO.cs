using UnityEngine;

/// <summary>
/// Define un Comandante jugable y su aura pasiva mientras permanece vivo en el tablero.
/// </summary>
[CreateAssetMenu(fileName = "NewCommander", menuName = "Command Grid/Commander")]
public class CommanderSO : ScriptableObject
{
    public string commanderId;
    public string commanderName;
    [TextArea(2, 4)] public string description;
    public Sprite portrait;
    public GameObject commanderPrefab;

    [Header("Aura en el tablero (mientras está vivo)")]
    public int bonusDamage = 0;
    public int bonusHeal = 0;
    public int bonusManaPerTurn = 0;
    public int extraMovesPerTurn = 0;
}
