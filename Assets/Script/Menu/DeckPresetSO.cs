using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewDeckPreset", menuName = "Command Grid/Deck Preset")]
public class DeckPresetSO : ScriptableObject
{
    public string deckName;
    [TextArea(2, 3)] public string description;
    public Color accentColor = new Color(0.88f, 0.72f, 0.40f, 1f);
    public Sprite icon;
    public bool isSubDeck = true;
    public List<CardSO> cards = new List<CardSO>();

    private void OnValidate()
    {
        DeckRules.ValidateCounts(cards, out int total, out int units, out int maxCopies);

        if (isSubDeck)
        {
            if (units > DeckRules.SubDeckMaxUnitCards)
                Debug.LogWarning($"[{deckName}] Sub-mazo: máximo {DeckRules.SubDeckMaxUnitCards} carta de invocación (actual: {units}).", this);

            if (maxCopies > DeckRules.MaxCopiesPerCard)
                Debug.LogWarning($"[{deckName}] Sub-mazo: máximo {DeckRules.MaxCopiesPerCard} copias por carta (actual: {maxCopies}).", this);
            return;
        }

        if (total > 0 && (total < DeckRules.MinDeckSize || total > DeckRules.MaxDeckSize))
        {
            Debug.LogWarning($"[{deckName}] Debe tener entre {DeckRules.MinDeckSize} y {DeckRules.MaxDeckSize} cartas (actual: {total}).", this);
        }

        if (units > DeckRules.MaxUnitCardsPerDeck)
        {
            Debug.LogWarning($"[{deckName}] Máximo {DeckRules.MaxUnitCardsPerDeck} cartas de invocación por mazo (actual: {units}).", this);
        }

        if (maxCopies > DeckRules.MaxCopiesPerCard)
        {
            Debug.LogWarning($"[{deckName}] Máximo {DeckRules.MaxCopiesPerCard} copias por carta no-unidad (actual: {maxCopies}).", this);
        }
    }
}
