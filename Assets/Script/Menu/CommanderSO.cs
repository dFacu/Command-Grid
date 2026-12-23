using UnityEngine;

/// <summary>
/// Define un Comandante jugable (o rival de la Torre) con su identidad visual, estadísticas base y habilidad de campo.
/// </summary>
[CreateAssetMenu(fileName = "NewCommander", menuName = "Command Grid/Commander")]
public class CommanderSO : ScriptableObject
{
    public string commanderId;
    public string commanderName;
    public Element affinityElement = Element.All;
    [TextArea(2, 4)] public string description;
    public Sprite portrait;
    public GameObject commanderPrefab;

    [Header("Estadísticas iniciales del Comandante")]
    public int baseMaxHealth = 15;
    public int startingShield = 0;

    [Header("Habilidad / Aura de campo (mientras está vivo)")]
    public int bonusDamage = 0;
    public int bonusHeal = 0;
    public int bonusManaPerTurn = 0;
    public int extraMovesPerTurn = 0;

    [Header("Mazo propio (cuando actúa como rival en la Torre)")]
    public DeckPresetSO signatureDeck;

    /// <summary>Devuelve el retrato asignado o, si está vacío, el sprite principal de su Prefab.</summary>
    public Sprite GetDisplayPortrait()
    {
        if (portrait != null)
            return portrait;

        if (commanderPrefab != null)
        {
            SpriteRenderer[] renderers = commanderPrefab.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].sortingOrder >= 0 && renderers[i].sprite != null)
                    return renderers[i].sprite;
            }
        }

        return null;
    }
}
