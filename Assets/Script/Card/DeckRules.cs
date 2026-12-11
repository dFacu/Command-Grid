using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reglas de construcción y saneamiento de mazos (Jugador e IA):
/// - Mazo final de 22 a 30 cartas (compuesto por 2 estilos distintos de 13 cartas = 26 cartas).
/// - 2 cartas de unidad de un mazo + 2 del otro = máximo 4 cartas de unidad por mazo combinado.
/// - Máximo 2 copias por cada carta.
/// </summary>
public static class DeckRules
{
    public const int MinDeckSize = 22;
    public const int MaxDeckSize = 30;
    public const int MaxUnitCardsPerDeck = 4;
    public const int MaxCopiesPerCard = 2;
    public const int SubDeckRecommendedSize = 13;
    public const int SubDeckMaxUnitCards = 2;

    public static bool IsUnitCard(CardSO card)
    {
        return card != null &&
               (card.type == CardType.Unit || card.effectType == EffectType.SpawnUnit);
    }

    /// <summary>
    /// Devuelve una copia filtrada cumpliendo: máximo 4 unidades en total (máx 2 copias de cada una),
    /// máximo 2 copias por carta y tope de 30 cartas.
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

            copyCounts.TryGetValue(card, out int existingCopies);
            if (existingCopies >= MaxCopiesPerCard)
            {
                Debug.LogWarning($"[{ownerLabel}] Se omitió copia extra de '{card.cardName}': máximo {MaxCopiesPerCard} copias por carta.");
                continue;
            }

            if (IsUnitCard(card))
            {
                if (unitCardsCount >= MaxUnitCardsPerDeck)
                {
                    Debug.LogWarning($"[{ownerLabel}] Se omitió '{card.cardName}': máximo {MaxUnitCardsPerDeck} cartas de invocación por mazo combinado.");
                    continue;
                }

                unitCardsCount++;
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

    /// <summary>
    /// Combina dos estilos distintos en un mazo único respetando máximo 4 unidades (2+2) y 2 copias por carta.
    /// </summary>
    public static List<CardSO> CombineDecks(DeckPresetSO first, DeckPresetSO second)
    {
        List<CardSO> combined = new List<CardSO>();
        if (first == null || second == null || first == second)
            return combined;

        if (first.cards != null)
            combined.AddRange(first.cards);

        if (second.cards != null)
            combined.AddRange(second.cards);

        return SanitizeDeck(combined, $"{first.deckName} + {second.deckName}");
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
                unitCards++;

            counts.TryGetValue(card, out int c);
            c++;
            counts[card] = c;
            if (c > maxNonUnitCopies)
                maxNonUnitCopies = c;
        }
    }
}
