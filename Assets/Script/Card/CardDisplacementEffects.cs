using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos de desplazamiento en el tablero: empuje, deslizamiento en línea, teletransporte y atracción.
/// </summary>
public static class CardDisplacementEffects
{
    /// <summary>Empuja unidades enemigas aplicando daño e impacto contra obstáculos cuando la carta lo indica.</summary>
    public static bool ApplyKnockback(CardExecutor exec, CardSO card, TileClick tile, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (targetOwner == null)
            return false;

        if (!exec.ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para el empuje.", checkRange: true))
            return false;

        // Golpe de Bastón: 2 de daño a un enemigo adyacente + empuje 1 casilla (+2 daño extra si choca).
        if (card.cardName == "Golpe de Bastón")
        {
            Unit enemy = tile.unitInCell != null ? tile.unitInCell.GetComponent<Unit>() : null;
            if (enemy == null || enemy.owner == null || enemy.owner.ownerType == owner.ownerType || enemy.IsImmuneToCardEffects())
            {
                exec.NotifyInvalidAction(owner, "Seleccioná un enemigo adyacente para golpear y empujar.");
                return false;
            }

            int baseDmg = exec.CalculateDamage(card, sourceUnit);
            sourceUnit.PlayAttackLunge(enemy.transform.position);
            enemy.TakeDamage(baseDmg);

            if (!enemy.isAnchoredThisTurn)
            {
                Vector2Int dir = GridControler.GetCardinalDirection(sourceUnit.currentCell, enemy.currentCell);
                Vector2Int nextCell = enemy.currentCell + dir;
                TileClick nextTile = GridControler.Instance != null ? GridControler.Instance.GetTile(nextCell) : null;

                if (nextTile != null && nextTile.IsFree())
                {
                    exec.StartCoroutine(TryPushInDirection(enemy, dir, new PushResult()));
                }
                else
                {
                    enemy.TakeDamage(2);
                    BattleLogUI.Log("¡Impacto contra obstáculo/borde (+2 de daño)!", BattleLogUI.LogCategory.System);
                }
            }

            exec.PlayCardEffect(card, tile.transform.position);
            return true;
        }

        // Corriente de Fondo: desliza enemigos en la fila o columna seleccionada 2 casillas y les hace daño.
        if (card.cardName == "Corriente de Fondo")
        {
            Vector2Int dir = GridControler.GetCardinalDirection(sourceUnit.currentCell, tile.cellCoords);
            bool sameRow = dir.x != 0;
            int lineDmg = exec.CalculateDamage(card, sourceUnit);
            List<Unit> lineEnemies = new List<Unit>();

            foreach (GameObject unitObj in targetOwner.units)
            {
                if (unitObj == null) continue;
                Unit u = unitObj.GetComponent<Unit>();
                if (u == null || u.health <= 0 || u.IsImmuneToCardEffects()) continue;
                if ((sameRow && u.currentCell.y == tile.cellCoords.y) || (!sameRow && u.currentCell.x == tile.cellCoords.x))
                    lineEnemies.Add(u);
            }

            if (lineEnemies.Count == 0)
            {
                exec.NotifyInvalidAction(owner, "No hay enemigos en esa fila o columna.");
                return false;
            }

            foreach (Unit u in lineEnemies)
            {
                u.TakeDamage(lineDmg);
                if (u.health > 0 && !u.isAnchoredThisTurn)
                    exec.StartCoroutine(PushStepsRoutine(u, dir, 2));
            }

            exec.PlayCardEffect(card, tile.transform.position);
            return true;
        }

        // Pulso Eólico / empuje radial estándar desde la casilla central.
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
            if (u.isAnchoredThisTurn)
                continue;

            Vector2Int dir = u.currentCell - centerCell;
            if (dir == Vector2Int.zero) dir = u.currentCell - sourceUnit.currentCell;
            dir = GridControler.GetCardinalDirection(Vector2Int.zero, dir);

            exec.StartCoroutine(TryPushInDirection(u, dir, new PushResult()));
            pushedCount++;
        }

        exec.PlayCardEffect(card, tile.transform.position);
        return pushedCount > 0;
    }

    /// <summary>Empuja a una unidad hasta N casillas seguidas en la dirección indicada mientras estén libres.</summary>
    public static IEnumerator PushStepsRoutine(Unit unit, Vector2Int dir, int steps)
    {
        for (int s = 0; s < steps; s++)
        {
            if (unit == null || unit.health <= 0 || unit.isAnchoredThisTurn || unit.IsImmuneToCardEffects())
                yield break;

            var res = new PushResult();
            yield return TryPushInDirection(unit, dir, res);
            if (!res.moved)
                yield break;
        }
    }

    /// <summary>Desplaza forzosamente a una unidad una casilla en la dirección indicada si está libre.</summary>
    public static IEnumerator TryPushInDirection(Unit unit, Vector2Int dir, PushResult result)
    {
        if (unit == null || GridControler.Instance == null || unit.IsImmuneToCardEffects() || unit.isAnchoredThisTurn)
        {
            result.moved = false;
            yield break;
        }

        Vector2Int nextCell = unit.currentCell + dir;
        TileClick nextTile = GridControler.Instance.GetTile(nextCell);
        if (nextTile != null && nextTile.IsFree())
        {
            yield return unit.StartCoroutine(unit.ForcedMoveTo(nextCell, 0.18f));
            result.moved = true;
            yield break;
        }

        result.moved = false;
    }

    /// <summary>Teletransporta a una unidad objetivo hacia una casilla libre dentro del alcance.</summary>
    public static bool TeleportUnit(CardExecutor exec, CardSO card, TileClick destination, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!exec.CanPrepareTeleport(card, target, owner, sourceUnit)) return false;
        if (target.isAnchoredThisTurn && target.owner != owner)
        {
            exec.NotifyInvalidAction(owner, "Esa unidad tiene Refuerzo Telúrico y no puede ser desplazada este turno.");
            return false;
        }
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

        if (!GridControler.IsCellInCardCastRange(card, sourceUnit, destination.cellCoords))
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

    /// <summary>Atrae a la unidad objetivo una casilla en dirección a la unidad que lanzó la carta.</summary>
    public static void PullUnitTowards(Unit target, Unit source)
    {
        if (target == null || source == null || GridControler.Instance == null || target.IsImmuneToCardEffects() || target.isAnchoredThisTurn)
            return;

        Vector2Int step = GridControler.GetCardinalDirection(target.currentCell, source.currentCell);
        Vector2Int dest = target.currentCell + step;
        TileClick destTile = GridControler.Instance.GetTile(dest);
        if (destTile != null && destTile.IsFree())
        {
            Vector2Int prev = target.currentCell;
            target.currentCell = dest;
            target.transform.position = new Vector3(dest.x, 0.5f, dest.y);
            GridControler.Instance.MoveUnitOnGrid(target, prev, dest);
            if (destTile.hasTrap)
                destTile.TriggerTrap(target);
            EffectZone.CheckFireMovement(target, dest);
        }
    }
}
