using System.Collections.Generic;
using UnityEngine;

public class AIDeckManager : MonoBehaviour
{
    public List<CardSO> allCards = new List<CardSO>();

    public List<CardSO> deck = new List<CardSO>();
    public List<CardSO> discard = new List<CardSO>();

    public int startingHandSize = 6;
    public int maxHandSize = 12;
    public int currentHandSize;

    private bool isInitialized;

    private void Start()
    {
        if (!isInitialized)
            InitializeDeck();
    }

    public void InitializeDeck()
    {
        isInitialized = true;
        deck.Clear();
        discard.Clear();

        // Copiamos las cartas configuradas cumpliendo las reglas de mazo (22-30 cartas, 2 unidades, máx 3 copias).
        allCards = DeckRules.SanitizeDeck(allCards, "Mazo IA");
        deck.AddRange(allCards);

        // Mezclamos el mazo.
        ShuffleDeck();

        Debug.Log($"Mazo de IA inicializado. Cartas disponibles: {deck.Count}");
    }

    public void ShuffleDeck()
    {
        for (int i = 0; i < deck.Count; i++)
        {
            CardSO tmp = deck[i];
            int r = Random.Range(i, deck.Count);
            deck[i] = deck[r];
            deck[r] = tmp;
        }
    }

    public CardSO DrawCard()
    {
        if (deck.Count == 0)
        {
            if (discard.Count == 0) return null;
            deck.AddRange(discard);
            discard.Clear();
            ShuffleDeck();
        }

        CardSO top = deck[0];
        deck.RemoveAt(0);
        return top;
    }

    public void Discard(CardSO card)
    {
        if (card != null) discard.Add(card);
    }
}