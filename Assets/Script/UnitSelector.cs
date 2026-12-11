using UnityEngine;
using UnityEngine.EventSystems;

public class UnitSelector : MonoBehaviour, IPointerClickHandler
{
    public Unit unit;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (CardMovement.IsTeleportSelectingDestination)
            return;

        if (TurnManager.Instance != null)
        {
            if (TurnManager.Instance.IsGameOver ||
                TurnManager.Instance.IsPaused ||
                TurnManager.Instance.currentTurn != TurnManager.TurnState.PlayerTurn)
            {
                return;
            }
        }

        if (Manager.Instance != null && Manager.Instance.player != null)
        {
            Manager.Instance.player.SelectUnit(unit);
        }
    }
}
