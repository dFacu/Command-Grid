using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos especiales de estado, curación global, obstáculos y Terremoto.
/// </summary>
public static class CardSpecialEffects
{
    /// <summary>Activa el estado de Ascenso sobre una unidad aliada (+daño por turno con límite de vida).</summary>
    public static bool ApplyAscension(CardExecutor exec, CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!exec.ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná una unidad aliada objetivo.", requireAlly: true, checkRange: true))
            return false;

        int bonusPerTurn = card.value > 0 ? card.value : 5;
        int maxTurns = card.duration > 0 ? card.duration : 5;
        target.ApplyAscension(bonusPerTurn, maxTurns);
        exec.PlayCardEffect(card, target.transform.position);
        return true;
    }

    /// <summary>Cura a todas las unidades aliadas en el tablero (y daña rivales si la carta es Tsunami).</summary>
    public static bool ApplyTeamHeal(CardExecutor exec, CardSO card, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || owner == null || !exec.ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        int amount = card.value > 0 ? card.value : 4;
        if (card.cardName == "Tsunami" && Manager.Instance != null)
        {
            PlayerResources rival = owner == Manager.Instance.player ? Manager.Instance.enemy : Manager.Instance.player;
            if (rival != null)
            {
                Vector2Int pushDir = owner.ownerType == Owner.Player ? Vector2Int.right : Vector2Int.left;
                foreach (var go in new List<GameObject>(rival.units))
                {
                    if (go == null) continue;
                    Unit enemy = go.GetComponent<Unit>();
                    if (enemy != null && enemy.health > 0 && !enemy.IsImmuneToCardEffects())
                    {
                        enemy.TakeDamage(amount);
                        if (enemy.health > 0)
                            exec.StartCoroutine(CardDisplacementEffects.PushStepsRoutine(enemy, pushDir, 2));
                    }
                }
            }
        }

        int healAmount = amount;
        if (sourceUnit.hasKalyarPassive && EffectZone.IsUnitInsideWaterZone(sourceUnit))
            healAmount += 1;
        healAmount += owner.GetCommanderHealBonus();

        bool healedAny = false;
        foreach (GameObject unitObj in owner.units)
        {
            if (unitObj == null) continue;
            Unit ally = unitObj.GetComponent<Unit>();
            if (ally == null || ally.health <= 0 || ally.IsImmuneToCardEffects()) continue;
            ally.Heal(healAmount);
            exec.PlayCardEffect(card, ally.transform.position);
            healedAny = true;
        }

        if (!healedAny)
            exec.NotifyInvalidAction(owner, "No hay aliados válidos para curar.");
        return healedAny;
    }

    /// <summary>Aplica protección total e inmovilización temporal (Baluarte Absoluto) a una unidad.</summary>
    public static bool ApplyAbsoluteBulwark(CardExecutor exec, CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!exec.ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná la unidad que querés proteger.", requireAlly: false, checkRange: true))
            return false;

        int rounds = card.duration > 0 ? card.duration : 2;
        target.ApplyBulwark(rounds);
        exec.PlayCardEffect(card, target.transform.position);
        return true;
    }

    /// <summary>Coloca un obstáculo (o una línea de 3 pilares en Muralla Viva) sobre casillas libres.</summary>
    public static bool PlaceObstacle(CardExecutor exec, CardSO card, TileClick tile, PlayerResources owner, Unit sourceUnit)
    {
        if (!exec.ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para colocar el obstáculo.", checkRange: true))
            return false;

        int turns = card.duration > 0 ? card.duration : 3;
        if (card.areaShape == AreaShape.Line3 && GridControler.Instance != null)
        {
            int placed = 0;
            Vector2Int dir = GridControler.GetCardinalDirection(sourceUnit.currentCell, tile.cellCoords);
            Vector2Int perp = dir.x != 0 ? Vector2Int.up : Vector2Int.right;
            for (int step = -1; step <= 1; step++)
            {
                TileClick t = GridControler.Instance.GetTile(tile.cellCoords + perp * step);
                if (t != null && t.IsFree())
                {
                    t.SetObstacle(turns, card.prefab);
                    placed++;
                }
            }
            if (placed == 0)
            {
                exec.NotifyInvalidAction(owner, "No hay casillas libres para levantar la muralla.");
                return false;
            }
            exec.PlayCardEffect(card, tile.transform.position);
            BattleLogUI.Log($"{sourceUnit.name.Replace("(Clone)", "").Trim()} levantó Muralla Viva ({placed} pilares).", BattleLogUI.LogCategory.System);
            return true;
        }

        if (!tile.IsFree())
        {
            exec.NotifyInvalidAction(owner, "La casilla ya está ocupada o bloqueada.");
            return false;
        }

        tile.SetObstacle(turns, card.prefab);
        exec.PlayCardEffect(card, tile.transform.position);
        BattleLogUI.Log($"{sourceUnit.name.Replace("(Clone)", "").Trim()} creó un obstáculo en {tile.cellCoords} ({turns} turnos).", BattleLogUI.LogCategory.System);
        return true;
    }

    /// <summary>Daña a todas las unidades enemigas y destruye todos los obstáculos y trampas del tablero.</summary>
    public static bool CastEarthquake(CardExecutor exec, CardSO card, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (card == null || owner == null || targetOwner == null || !exec.ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        int dmg = card.value > 0 ? card.value : 4;
        var enemies = new List<Unit>();
        foreach (var go in targetOwner.units)
        {
            if (go == null) continue;
            Unit u = go.GetComponent<Unit>();
            if (u != null && u.health > 0 && !u.IsImmuneToCardEffects())
                enemies.Add(u);
        }

        Vector2Int pushBack = owner.ownerType == Owner.Player ? Vector2Int.right : Vector2Int.left;
        for (int i = 0; i < enemies.Count; i++)
        {
            enemies[i].TakeDamage(dmg);
            if (enemies[i] != null && enemies[i].health > 0)
                exec.StartCoroutine(CardDisplacementEffects.TryPushInDirection(enemies[i], pushBack, new PushResult()));
        }

        foreach (var t in Object.FindObjectsByType<TileClick>())
        {
            if (t == null) continue;
            t.ClearObstacle();
            t.ClearTrap();
        }

        exec.PlayCardEffect(card, new Vector3(3.5f, 0.5f, 2f));
        BattleLogUI.Log($"¡Terremoto! {dmg} de daño a todos los enemigos y tablero despejado.", BattleLogUI.LogCategory.System);
        return true;
    }
}
