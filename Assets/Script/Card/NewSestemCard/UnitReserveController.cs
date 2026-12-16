using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Mantiene las cartas de invocación (SpawnUnit) en una reserva aparte del mazo de robo,
/// permitiendo invocarlas en cuanto el jugador tenga PC disponibles.
/// </summary>
public class UnitReserveController : MonoBehaviour
{
    public static UnitReserveController Instance { get; private set; }
    public static bool IsSelectingSpawnTile => Instance != null && Instance.selectedCard != null;

    private readonly List<CardSO> reservedUnits = new List<CardSO>();
    private CardSO selectedCard;

    public IReadOnlyList<CardSO> ReservedUnits => reservedUnits;
    public CardSO SelectedCard => selectedCard;

    public event Action OnReserveChanged;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (selectedCard == null)
            return;

        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver ||
             TurnManager.Instance.IsPaused ||
             TurnManager.Instance.currentTurn != TurnManager.TurnState.PlayerTurn))
        {
            CancelSelection();
            return;
        }

        if (GameInput.WasSecondaryPressedThisFrame || GameInput.WasEscapePressedThisFrame)
        {
            CancelSelection();
        }
    }

    /// <summary>
    /// Separa las cartas SpawnUnit hacia la reserva y devuelve el resto para el mazo de robo.
    /// </summary>
    public List<CardSO> ExtractUnitsFromDeck(List<CardSO> fullDeck)
    {
        reservedUnits.Clear();
        selectedCard = null;

        List<CardSO> drawDeck = new List<CardSO>();
        if (fullDeck != null)
        {
            for (int i = 0; i < fullDeck.Count; i++)
            {
                CardSO card = fullDeck[i];
                if (card == null) continue;

                if (card.effectType == EffectType.SpawnUnit)
                    reservedUnits.Add(card);
                else
                    drawDeck.Add(card);
            }
        }

        OnReserveChanged?.Invoke();
        return drawDeck;
    }

    public void BeginSpawnSelection(CardSO unitCard)
    {
        if (unitCard == null || !reservedUnits.Contains(unitCard))
            return;

        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver ||
             TurnManager.Instance.IsPaused ||
             TurnManager.Instance.currentTurn != TurnManager.TurnState.PlayerTurn))
            return;

        PlayerResources player = Manager.Instance != null ? Manager.Instance.player : null;
        if (player == null)
            return;

        if (player.currentPoints < unitCard.cost)
        {
            CombatToastUI.Show($"Puntos insuficientes ({player.currentPoints}/{unitCard.cost} PC).");
            AudioManager.Play(AudioManager.SfxType.Error, 0.7f);
            return;
        }

        if (selectedCard == unitCard)
        {
            CancelSelection();
            return;
        }

        selectedCard = unitCard;
        GridCellHighlighter.SetCardPreview(unitCard, player.GetCommanderUnit(), null, null);
        CombatToastUI.Show($"Elegí una casilla válida para invocar a {unitCard.cardName}.", false);
        OnReserveChanged?.Invoke();
    }

    public bool TryCompleteSpawnOnTile(TileClick tile)
    {
        if (selectedCard == null || tile == null)
            return false;

        PlayerResources player = Manager.Instance != null ? Manager.Instance.player : null;
        PlayerResources enemy = Manager.Instance != null ? Manager.Instance.enemy : null;
        if (player == null || CardExecutor.Instance == null)
            return false;

        if (player.currentPoints < selectedCard.cost)
        {
            CombatToastUI.Show($"Puntos insuficientes ({player.currentPoints}/{selectedCard.cost} PC).");
            CancelSelection();
            return false;
        }

        bool executed = CardExecutor.Instance.PlayExecuter(
            selectedCard,
            tile,
            null,
            player,
            enemy,
            player.GetCommanderUnit()
        );

        if (!executed)
            return false;

        player.SpendPoints(selectedCard.cost);
        AudioManager.Play(AudioManager.SfxType.Summon, 0.85f);

        string playerName = string.IsNullOrEmpty(player.ownerName) ? "Jugador" : player.ownerName;
        BattleLogUI.Log($"{playerName} invocó a {selectedCard.cardName} desde la Reserva.", BattleLogUI.LogCategory.Player);

        reservedUnits.Remove(selectedCard);
        selectedCard = null;
        GridCellHighlighter.ClearCardPreview();
        OnReserveChanged?.Invoke();
        return true;
    }

    public void CancelSelection()
    {
        if (selectedCard == null)
            return;

        selectedCard = null;
        GridCellHighlighter.ClearCardPreview();
        OnReserveChanged?.Invoke();
    }
}
