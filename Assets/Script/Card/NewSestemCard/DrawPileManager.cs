using System.Collections.Generic;
using SinuousProductions;
using TMPro;
using UnityEngine;
using Utility = SinuousProductions.Utility;

public class DrawPileManager : MonoBehaviour
{
    public List<CardSO> drawPile = new List<CardSO>();

    public int startingHandSize = 6;
    public int maxHandSize;
    public int currentHandSize;

    private HandManager handManager;
    private DiscardManager discardManager;
    public TextMeshProUGUI drawPileCounter;

    void Start()
    {
        handManager = FindAnyObjectByType<HandManager>();
        discardManager = FindAnyObjectByType<DiscardManager>();
    }

    void Update()
    {
        if (handManager != null)
        {
            currentHandSize = handManager.cardsInHand.Count;
        }
    }

    public void MakeDrawPile(List<CardSO> cardsToAdd)
    {
        drawPile.Clear();

        if (cardsToAdd != null)
            drawPile.AddRange(cardsToAdd);

        drawPile.RemoveAll(card => card == null);

        Utility.Shuffle(drawPile);

        UpdateDrawPileCount();

        Debug.Log($"Mazo del jugador mezclado: {drawPile.Count} cartas.");
    }

    public void BattleSetup(int numberOfCardsToDraw, int setMaxHandSize)
    {
        maxHandSize = setMaxHandSize;
        if (handManager == null)
            handManager = FindAnyObjectByType<HandManager>();

        for (int i = 0; i < numberOfCardsToDraw; i++)
        {
            DrawCard(handManager);
        }
    }

    public void DrawCard(HandManager targetHandManager)
    {
        if (TurnManager.Instance != null)
        {
            if (TurnManager.Instance.IsGameOver ||
                TurnManager.Instance.currentTurn != TurnManager.TurnState.PlayerTurn)
            {
                return;
            }
        }

        if (targetHandManager == null)
            targetHandManager = handManager != null ? handManager : FindAnyObjectByType<HandManager>();

        if (targetHandManager == null)
            return;

        if (drawPile.Count == 0)
        {
            RefillDeckFromDiscard();
        }

        if (drawPile.Count == 0)
            return;

        currentHandSize = targetHandManager.cardsInHand.Count;

        if (currentHandSize >= maxHandSize)
            return;

        CardSO nextCard = drawPile[0];

        targetHandManager.AddCardToHand(nextCard);
        AudioManager.Play(AudioManager.SfxType.Draw, 0.55f);

        drawPile.RemoveAt(0);

        currentHandSize = targetHandManager.cardsInHand.Count;

        UpdateDrawPileCount();
    }

    private void RefillDeckFromDiscard()
    {
        if (discardManager == null)
            discardManager = FindAnyObjectByType<DiscardManager>();

        if (discardManager == null)
            return;

        List<CardSO> recycled = discardManager.PullAllFromDiscard();
        if (recycled == null || recycled.Count == 0)
            return;

        drawPile.AddRange(recycled);
        drawPile.RemoveAll(card => card == null);
        Utility.Shuffle(drawPile);
        UpdateDrawPileCount();

        Debug.Log($"Mazo reabastecido desde el descarte: {drawPile.Count} cartas.");
    }

    private void UpdateDrawPileCount()
    {
        if (drawPileCounter != null)
            drawPileCounter.text = drawPile.Count.ToString();
    }
}
