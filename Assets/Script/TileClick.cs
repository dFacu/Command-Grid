using UnityEngine;
using UnityEngine.EventSystems;

public class TileClick : MonoBehaviour, IPointerClickHandler
{
    public Vector2Int cellCoords; // coordenadas lógicas del tile
    public bool occupied = false;

    public GameObject unitInCell;

    public bool hasTrap = false;
    public int trapDamage = 0;
    public int trapSplashDamage = 0;
    public bool trapImmobilizes = false;
    public bool trapDrainsMana = false;
    public PlayerResources trapOwner;

    public bool hasObstacle = false;
    public int obstacleTurnsRemaining = 0;
    private GameObject obstacleVisual;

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
        if (hasObstacle)
            return false;

        if (occupied && unitInCell == null)
        {
            occupied = false;
        }

        return !occupied && unitInCell == null;
    }

    public void SetObstacle(int turns, GameObject visualPrefab = null)
    {
        hasObstacle = true;
        obstacleTurnsRemaining = Mathf.Max(1, turns);

        if (obstacleVisual != null)
            Destroy(obstacleVisual);

        if (visualPrefab != null)
        {
            obstacleVisual = Instantiate(visualPrefab, transform.position + Vector3.up * 0.35f, Quaternion.identity, transform);
        }
        else
        {
            obstacleVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obstacleVisual.name = "ObstacleRock";
            obstacleVisual.transform.SetParent(transform, false);
            obstacleVisual.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            obstacleVisual.transform.localScale = new Vector3(0.72f, 0.72f, 0.72f);
            var col = obstacleVisual.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var rend = obstacleVisual.GetComponent<Renderer>();
            if (rend != null) rend.material.color = new Color(0.36f, 0.30f, 0.25f, 1f);
        }

        GridCellHighlighter.RefreshBoardVisuals();
    }

    public void ClearObstacle()
    {
        if (!hasObstacle) return;
        hasObstacle = false;
        obstacleTurnsRemaining = 0;
        if (obstacleVisual != null)
        {
            Destroy(obstacleVisual);
            obstacleVisual = null;
        }
        GridCellHighlighter.RefreshBoardVisuals();
    }

    public void ClearTrap()
    {
        if (!hasTrap) return;
        hasTrap = false;
        trapDamage = 0;
        trapSplashDamage = 0;
        trapImmobilizes = false;
        trapDrainsMana = false;
        trapOwner = null;
        Renderer cellRenderer = GetComponent<Renderer>();
        if (cellRenderer != null)
            cellRenderer.SetPropertyBlock(null);
    }

    public void TickObstacleTurn()
    {
        if (!hasObstacle) return;

        obstacleTurnsRemaining--;
        if (obstacleTurnsRemaining <= 0)
        {
            hasObstacle = false;
            obstacleTurnsRemaining = 0;
            if (obstacleVisual != null)
            {
                Destroy(obstacleVisual);
                obstacleVisual = null;
            }
            GridCellHighlighter.RefreshBoardVisuals();
        }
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

        if (unit.IsImmuneToCardEffects())
            return;

        // Solo se activa cuando una unidad enemiga entra en la casilla.
        if (trapOwner != null && unit.owner != null && unit.owner.ownerType == trapOwner.ownerType)
            return;

        int damage = trapDamage;
        int splash = trapSplashDamage;
        bool immobilize = trapImmobilizes;
        bool drainsMana = trapDrainsMana;
        PlayerResources ownerOfTrap = trapOwner;
        hasTrap = false;
        trapDamage = 0;
        trapSplashDamage = 0;
        trapImmobilizes = false;
        trapDrainsMana = false;
        trapOwner = null;

        Renderer cellRenderer = GetComponent<Renderer>();
        if (cellRenderer != null)
            cellRenderer.SetPropertyBlock(null);

        unit.TakeDamage(damage);
        if (immobilize)
            unit.Petrify(1);
        if (drainsMana && unit.owner != null)
            unit.owner.pendingManaPenalty += 1;

        if (splash > 0 && GridControler.Instance != null)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int i = 0; i < dirs.Length; i++)
            {
                TileClick adj = GridControler.Instance.GetTile(cellCoords + dirs[i]);
                if (adj != null && adj.unitInCell != null)
                {
                    Unit adjUnit = adj.unitInCell.GetComponent<Unit>();
                    if (adjUnit != null && !adjUnit.IsImmuneToCardEffects() &&
                        (ownerOfTrap == null || adjUnit.owner == null || adjUnit.owner.ownerType != ownerOfTrap.ownerType))
                    {
                        adjUnit.TakeDamage(splash);
                    }
                }
            }
        }
        Debug.Log($"¡Trampa activada! {unit.name} recibió {damage} de daño.");
        BattleLogUI.Log($"¡Trampa activada sobre {unit.name.Replace("(Clone)", "").Trim()} (-{damage} HP)!", BattleLogUI.LogCategory.System);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (CardMovement.IsTeleportSelectingDestination)
            return;

        if (UnitReserveController.IsSelectingSpawnTile)
        {
            UnitReserveController.Instance.TryCompleteSpawnOnTile(this);
            return;
        }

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
            if (unitInCell != null)
            {
                Unit unitOnTile = unitInCell.GetComponent<Unit>();
                if (unitOnTile != null && unitOnTile.owner == Manager.Instance.player)
                {
                    Manager.Instance.player.SelectUnit(unitOnTile);
                    return;
                }
            }

            Manager.Instance.player.TryMoveOrAttack(cellCoords);
        }
    }
}
