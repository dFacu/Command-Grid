using System.Collections.Generic;
using UnityEngine;

public class DeckManager : MonoBehaviour
{
    public List<CardSO> allCards = new List<CardSO>();

    public int startingHandSize = 6;
    public int maxHandSize = 12;
    public int currentHandSize;

    private HandManager handManager;
    private DrawPileManager drawPileManager;

    private void Awake()
    {
        if (drawPileManager == null)
            drawPileManager = FindAnyObjectByType<DrawPileManager>();

        if (handManager == null)
            handManager = FindAnyObjectByType<HandManager>();
    }

    private void Start()
    {
        if (SelectedDeckSession.HasSelection)
        {
            allCards = new List<CardSO>(SelectedDeckSession.SelectedCards);
        }
        else if (CustomDeckService.HasCustomDeck)
        {
            allCards = CustomDeckService.LoadCustomDeck();
        }

        allCards = DeckRules.SanitizeDeck(allCards, "Mazo Jugador");

        BattleSetup();
    }

    public void BattleSetup()
    {
        if (handManager != null)
            handManager.BattleSetup(maxHandSize);

        List<CardSO> drawCards = allCards;
        if (UnitReserveController.Instance != null)
        {
            drawCards = UnitReserveController.Instance.ExtractUnitsFromDeck(allCards);
        }

        if (drawPileManager != null)
        {
            drawPileManager.MakeDrawPile(drawCards);
            drawPileManager.BattleSetup(startingHandSize, maxHandSize);
        }
    }
}
