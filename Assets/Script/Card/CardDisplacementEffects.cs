using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos de desplazamiento en el tablero: empuje en cadena, teletransporte y atracción.
/// </summary>
public static class CardDisplacementEffects
{
    public static bool ApplyKnockback(CardExecutor exec, CardSO card, TileClick tile, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (!exec.ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para el empuje.", checkRange: true))
            return false;

        Vector2Int centerCell = tile.cellCoords;
        int areaRadius = card.areaSize > 0 ? card.areaSize : 1;
        List<Unit> affectedUnits = new List<Unit>();

        foreach (GameObject unitObj in targetOwner.units)
        {
            if (unitObj == null) continue;
            Unit u = unitObj.GetComponent<Unit>();
            if (u == null || u.IsImmuneToCardEffects()) continue;
            int manhattan = Mathf.Abs(u.currentCell.x - centerCell.x) + Mathf.Abs(u.currentCell.y - centerCell.y);
            if (manhattan <= areaRadius)
                affectedUnits.Add(u);
        }

        if (affectedUnits.Count == 0)
        {
            exec.NotifyInvalidAction(owner, "No hay enemigos válidos en el área de empuje.");
            return false;
        }

        int pushedCount = 0;
        foreach (Unit u in affectedUnits)
        {
            Vector2Int dir = u.currentCell - centerCell;
            if (dir == Vector2Int.zero) dir = u.currentCell - sourceUnit.currentCell;
            dir = new Vector2Int(dir.x == 0 ? 0 : (dir.x > 0 ? 1 : -1), dir.y == 0 ? 0 : (dir.y > 0 ? 1 : -1));
            if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)) dir.y = 0;
            else dir.x = 0;
            if (dir == Vector2Int.zero) dir = Vector2Int.right;

            var res = new PushResult();
            exec.StartCoroutine(TryPushInDirection(u, dir, res));
            pushedCount++;
        }

        exec.PlayCardEffect(card, tile.transform.position);
        return pushedCount > 0;
    }

    private static IEnumerator TryPushInDirection(Unit unit, Vector2Int dir, PushResult result)
    {
        if (unit == null || GridControler.Instance == null || unit.IsImmuneToCardEffects())
        {
            result.moved = false;
            yield break;
        }

        Vector2Int nextCell = unit.currentCell + dir;
        TileClick nextTile = GridControler.Instance.GetTile(nextCell);
        if (nextTile != null && nextTile.IsFree())
        {
            yield return unit.StartCoroutine(unit.ForcedMoveTo(nextCell, 0.2f));
            result.moved = true;
            yield break;
        }

        result.moved = false;
    }

    public static bool TeleportUnit(CardExecutor exec, CardSO card, TileClick destination, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!exec.CanPrepareTeleport(card, target, owner, sourceUnit)) return false;
        if (destination == null)
        {
            exec.NotifyInvalidAction(owner, "Seleccioná una casilla válida de destino.");
            return false;
        }
        if (!destination.IsFree() && destination.unitInCell != target.gameObject)
        {
            exec.NotifyInvalidAction(owner, "La casilla de destino está ocupada.");
            return false;
        }

        bool globalRange = EffectZone.IsUnitInsideNexus(sourceUnit);
        if (!globalRange && Vector2Int.Distance(sourceUnit.currentCell, destination.cellCoords) > card.distance)
        {
            exec.NotifyInvalidAction(owner, "La casilla está fuera del alcance.");
            return false;
        }

        Vector2Int previousCell = target.currentCell;
        target.currentCell = destination.cellCoords;
        target.transform.position = new Vector3(destination.cellCoords.x, 0.5f, destination.cellCoords.y);

        if (GridControler.Instance != null)
            GridControler.Instance.MoveUnitOnGrid(target, previousCell, destination.cellCoords);
        if (destination.hasTrap)
            destination.TriggerTrap(target);

        EffectZone.CheckFireMovement(target, destination.cellCoords);
        exec.PlayCardEffect(card, destination.transform.position);
        return true;
    }

    public static void PullUnitTowards(Unit target, Unit source)
    {
        if (target == null || source == null || GridControler.Instance == null || target.IsImmuneToCardEffects())
            return;

        Vector2Int diff = source.currentCell - target.currentCell;
        Vector2Int step = new Vector2Int(diff.x == 0 ? 0 : (diff.x > 0 ? 1 : -1), diff.y == 0 ? 0 : (diff.y > 0 ? 1 : -1));
        if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y)) step.y = 0;
        else step.x = 0;

        Vector2Int dest = target.currentCell + step;
        TileClick destTile = GridControler.Instance.GetTile(dest);
        if (destTile != null && destTile.IsFree())
        {
            Vector2Int prev = target.currentCell;
            target.currentCell = dest;
            target.transform.position = new Vector3(dest.x, 0.5f, dest.y);
            GridControler.Instance.MoveUnitOnGrid(target, prev, dest);
        }
    }
}
