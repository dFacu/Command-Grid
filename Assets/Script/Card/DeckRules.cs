using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reglas de construcción y saneamiento de mazos (Jugador e IA):
/// - Mínimo 22 y máximo 30 cartas por mazo.
/// - Máximo 2 cartas de invocación de unidades por mazo.
/// - Máximo 3 copias por cada carta que no sea invocación de unidad.
/// </summary>
public static class DeckRules
{
    public const int MinDeckSize = 22;
    public const int MaxDeckSize = 30;
    public const int MaxUnitCardsPerDeck = 2;
    public const int MaxCopiesPerCard = 3;

    public static bool IsUnitCard(CardSO card)
    {
        return card != null &&
               (card.type == CardType.Unit || card.effectType == EffectType.SpawnUnit);
    }

    /// <summary>
    /// Devuelve una copia filtrada cumpliendo: máximo 2 unidades en total,
    /// máximo 3 copias por carta y tope de 30 cartas. Emite advertencia si queda fuera de 22..30.
    /// </summary>
    public static List<CardSO> SanitizeDeck(IEnumerable<CardSO> source, string ownerLabel)
    {
        List<CardSO> result = new List<CardSO>();
        if (source == null)
            return result;

        int unitCardsCount = 0;
        Dictionary<CardSO, int> copyCounts = new Dictionary<CardSO, int>();

        foreach (CardSO card in source)
        {
            if (card == null)
                continue;

            if (result.Count >= MaxDeckSize)
            {
                Debug.LogWarning($"[{ownerLabel}] El mazo supera el máximo de {MaxDeckSize} cartas. Se omiten cartas extra.");
                break;
            }

            if (IsUnitCard(card))
            {
                if (unitCardsCount >= MaxUnitCardsPerDeck)
                {
                    Debug.LogWarning($"[{ownerLabel}] Se omitió '{card.cardName}': máximo {MaxUnitCardsPerDeck} cartas de invocación por mazo.");
                    continue;
                }

                unitCardsCount++;
                result.Add(card);
                continue;
            }

            copyCounts.TryGetValue(card, out int existingCopies);
            if (existingCopies >= MaxCopiesPerCard)
            {
                Debug.LogWarning($"[{ownerLabel}] Se omitió copia extra de '{card.cardName}': máximo {MaxCopiesPerCard} copias por carta.");
                continue;
            }

            copyCounts[card] = existingCopies + 1;
            result.Add(card);
        }

        if (result.Count < MinDeckSize)
        {
            Debug.LogWarning($"[{ownerLabel}] El mazo tiene {result.Count} cartas (mínimo recomendado: {MinDeckSize}, máximo: {MaxDeckSize}).");
        }

        return result;
    }

    public static void ValidateCounts(
        IList<CardSO> cards,
        out int totalCards,
        out int unitCards,
        out int maxNonUnitCopies)
    {
        totalCards = 0;
        unitCards = 0;
        maxNonUnitCopies = 0;

        if (cards == null)
            return;

        Dictionary<CardSO, int> counts = new Dictionary<CardSO, int>();
        foreach (CardSO card in cards)
        {
            if (card == null) continue;
            totalCards++;

            if (IsUnitCard(card))
            {
                unitCards++;
            }
            else
            {
                counts.TryGetValue(card, out int c);
                c++;
                counts[card] = c;
                if (c > maxNonUnitCopies)
                    maxNonUnitCopies = c;
            }
        }
    }
}
