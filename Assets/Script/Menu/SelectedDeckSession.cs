using System.Collections.Generic;

/// <summary>
/// Mantiene el mazo seleccionado en el menú principal al cargar la escena de batalla.
/// </summary>
public static class SelectedDeckSession
{
    public static string SelectedDeckName { get; private set; }
    public static List<CardSO> SelectedCards { get; private set; }

    public static bool HasSelection => SelectedCards != null && SelectedCards.Count > 0;

    public static void SetDeck(DeckPresetSO preset)
    {
        if (preset == null || preset.cards == null || preset.cards.Count == 0)
            return;

        SelectedDeckName = preset.deckName;
        SelectedCards = DeckRules.SanitizeDeck(preset.cards, $"Mazo {preset.deckName}");
    }

    public static void Clear()
    {
        SelectedDeckName = null;
        SelectedCards = null;
    }
}
