using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewDeckPreset", menuName = "Command Grid/Deck Preset")]
public class DeckPresetSO : ScriptableObject
{
    public string deckName;
    [TextArea(2, 3)] public string description;
    public Color accentColor = new Color(0.88f, 0.72f, 0.40f, 1f);
    public Sprite icon;
    public List<CardSO> cards = new List<CardSO>();
}
