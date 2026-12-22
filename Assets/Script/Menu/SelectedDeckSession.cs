using System.Collections.Generic;

/// <summary>
/// Mantiene la selección de mazos combinados y el modo de partida (Normal / Tutorial) entre escenas.
/// </summary>
public static class SelectedDeckSession
{
    public static string SelectedDeckName { get; private set; }
    public static string PrimaryDeckName { get; private set; }
    public static string SecondaryDeckName { get; private set; }
    public static List<CardSO> SelectedCards { get; private set; }
    public static bool IsTutorialMode { get; private set; }

    public static bool HasSelection => SelectedCards != null && SelectedCards.Count > 0;

    public static void SetDeck(DeckPresetSO preset)
    {
        if (preset == null || preset.cards == null || preset.cards.Count == 0)
            return;

        IsTutorialMode = false;
        PrimaryDeckName = preset.deckName;
        SecondaryDeckName = null;
        SelectedDeckName = preset.deckName;
        SelectedCards = DeckRules.SanitizeDeck(preset.cards, $"Mazo {preset.deckName}");
    }

    public static void SetCombinedDecks(DeckPresetSO first, DeckPresetSO second)
    {
        if (first == null || second == null || first == second)
            return;

        IsTutorialMode = false;
        PrimaryDeckName = first.deckName;
        SecondaryDeckName = second.deckName;
        SelectedDeckName = $"{first.deckName} + {second.deckName}";
        SelectedCards = DeckRules.CombineDecks(first, second);
    }

    public static void SetCustomDeck(string deckName, List<CardSO> cards)
    {
        SelectedDeckName = string.IsNullOrEmpty(deckName) ? "Mazo Personalizado" : deckName;
        PrimaryDeckName = SelectedDeckName;
        SecondaryDeckName = string.Empty;
        SelectedCards = cards != null ? new List<CardSO>(cards) : new List<CardSO>();
        IsTutorialMode = false;
    }

    public static void SetTutorialMode(bool enabled)
    {
        IsTutorialMode = enabled;
    }

    public static void Clear()
    {
        SelectedDeckName = null;
        PrimaryDeckName = null;
        SecondaryDeckName = null;
        SelectedCards = null;
        IsTutorialMode = false;
    }
}
