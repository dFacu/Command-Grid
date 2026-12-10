using UnityEngine;
using UnityEngine.EventSystems;

public class TileClick : MonoBehaviour, IPointerClickHandler
{
    public Vector2Int cellCoords; // coordenadas lógicas del tile
    public bool occupied = false;

    public GameObject unitInCell;

    public bool hasTrap = false;
    public int trapDamage = 0;

    private void Start()
    {
        // Convertimos la posición del mundo a coordenadas de grilla
        cellCoords = new Vector2Int(
            Mathf.RoundToInt(transform.position.x),
            Mathf.RoundToInt(transform.position.z)
        );
    }

    public bool IsFree()
    {
        if (occupied && unitInCell == null)
        {
            occupied = false;
        }

        return !occupied && unitInCell == null;
    }

    public void SetUnit(GameObject unit)
    {
        unitInCell = unit;
        occupied = unit != null;
    }

    public void ClearUnit()
    {
        unitInCell = null;
        occupied = false;
    }

    public void TriggerTrap(Unit unit)
    {
        if (!hasTrap || unit == null)
            return;

        unit.TakeDamage(trapDamage);
        hasTrap = false;
        trapDamage = 0;
        Debug.Log($"¡Trampa explotó! {unit.name} recibió daño.");
        BattleLogUI.Log($"¡Trampa activada sobre {unit.name.Replace("(Clone)", "").Trim()}!", BattleLogUI.LogCategory.System);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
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
            Manager.Instance.player.TryMoveOrAttack(cellCoords);
        }
    }
}
