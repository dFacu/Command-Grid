using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Efectos específicos de las cartas de Fuego, Trueno, Tierra y Agua (mejoras, quemadura, carga, cadenas y áreas).
/// </summary>
public static class CardElementalEffects
{
    /// <summary>Ejecuta cartas de mejora (EffectType.Buff) como Chispa de Furia y Sobrecarga.</summary>
    public static bool ApplyBuffCard(CardExecutor exec, CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        // Si se soltó sobre el tablero sin unidad pero cerca de sourceUnit, permitir aplicarlo sobre la propia unidad seleccionada.
        if (target == null && sourceUnit != null)
            target = sourceUnit;

        if (!exec.ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná una unidad aliada para potenciar.", requireAlly: true, checkRange: true))
            return false;

        int bonus = Mathf.Max(1, card.value);

        if (card.cardName == "Chispa de Furia")
        {
            target.nextAttackBonusDamage += bonus;
            target.nextAttackAppliesBurn = true;
            BattleLogUI.Log($"{CleanName(target)} ganó Chispa de Furia (+{bonus} daño y Quemadura en su próximo ataque).", BattleLogUI.LogCategory.System);
        }
        else if (card.cardName == "Sobrecarga")
        {
            target.nextThunderBonusDamage += bonus;
            BattleLogUI.Log($"{CleanName(target)} activó Sobrecarga (+{bonus} daño Trueno).", BattleLogUI.LogCategory.System);

            if (owner.ownerType == Owner.Player)
            {
                DrawPileManager drawPile = Object.FindAnyObjectByType<DrawPileManager>();
                HandManager hand = Object.FindAnyObjectByType<HandManager>();
                if (drawPile != null && hand != null)
                    drawPile.DrawCard(hand);
            }
        }
        else
        {
            target.nextAttackBonusDamage += bonus;
        }

        exec.PlayCardEffect(card, target.transform.position);
        return true;
    }

    /// <summary>Ejecuta cartas de debilitamiento directo (EffectType.Debuff) sobre un enemigo.</summary>
    public static bool ApplyDebuffCard(CardExecutor exec, CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!exec.ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná una unidad enemiga.", requireAlly: false, checkRange: true))
            return false;

        if (target.owner.ownerType == owner.ownerType)
        {
            exec.NotifyInvalidAction(owner, "Solo podés usar esta carta sobre un enemigo.");
            return false;
        }

        if (card.elements == Element.Fire)
            target.ApplyBurn(Mathf.Max(1, card.duration), Mathf.Max(1, card.value));
        else if (IsThunderElement(card.elements))
            target.ApplyCharged();
        else
            target.Petrify(Mathf.Max(1, card.duration));

        exec.PlayCardEffect(card, target.transform.position);
        return true;
    }

    /// <summary>Calcula el daño modificado para cartas de ataque directo y consume mejoras temporales.</summary>
    public static int ComputeElementalDamage(CardSO card, Unit target, Unit sourceUnit, int baseDamage)
    {
        if (card == null || target == null)
            return baseDamage;

        int dmg = baseDamage;

        // Fuego: Ascua Veloz (+1 si ya está Quemado).
        if (card.cardName == "Ascua Veloz" && target.IsBurned)
            dmg += 1;

        // Fuego: Avivar el Fuego (4 + turnos restantes de quemadura + bonos).
        if (card.cardName == "Avivar el Fuego")
            dmg = (dmg - card.value) + 4 + target.ConsumeBurn();

        // Trueno: Disparo Preciso (+1 si está en la misma fila o columna).
        if (card.cardName == "Disparo Preciso" && sourceUnit != null)
        {
            if (target.currentCell.x == sourceUnit.currentCell.x || target.currentCell.y == sourceUnit.currentCell.y)
                dmg += 1;
        }

        // Mejoras temporales de la unidad atacante (Chispa de Furia / Sobrecarga).
        if (sourceUnit != null)
        {
            if (sourceUnit.nextAttackBonusDamage > 0)
            {
                dmg += sourceUnit.nextAttackBonusDamage;
                sourceUnit.nextAttackBonusDamage = 0;
            }
            if (IsThunderElement(card.elements) && sourceUnit.nextThunderBonusDamage > 0)
            {
                dmg += sourceUnit.nextThunderBonusDamage;
                sourceUnit.nextThunderBonusDamage = 0;
            }
        }

        // Trueno: Cargado (+2 de daño al recibir golpe de Trueno/Aire).
        if (IsThunderElement(card.elements) && card.cardName != "Flecha Voltaica" && card.cardName != "Sentencia del Cielo" && target.ConsumeCharged())
            dmg += 2;

        return dmg;
    }

    /// <summary>Aplica efectos secundarios tras golpear a un objetivo (Quemadura, Cargado, cadenas, aturdimiento).</summary>
    public static void ApplyPostHitEffects(CardSO card, Unit target, Unit sourceUnit, PlayerResources owner)
    {
        if (card == null || target == null)
            return;

        if (sourceUnit != null && sourceUnit.nextAttackAppliesBurn)
        {
            sourceUnit.nextAttackAppliesBurn = false;
            target.ApplyBurn(2, 1);
        }

        if (card.cardName == "Llamarada")
        {
            target.ApplyBurn(2, 1);
        }
        else if (card.cardName == "Flecha Voltaica")
        {
            target.ApplyCharged();
        }
        else if (card.cardName == "Relámpago Encadenado")
        {
            ChainLightning(target, owner, maxTargets: 2, chainDamage: 2);
        }
        else if (card.cardName == "Disparo de Pararrayos")
        {
            ApplyCrossLightning(target.currentCell, owner, damage: 2);
        }
        else if (card.cardName == "Sentencia del Cielo")
        {
            bool wasCharged = target.ConsumeCharged();
            bool inWater = EffectZone.IsUnitInsideWaterZone(target);
            if (wasCharged)
                target.TakeDamage(2);
            if (wasCharged || inWater)
                target.Petrify(1);
        }
    }

    /// <summary>Ejecuta ataques en área (líneas, conos, 2x2, 3x3, cruz y tablero completo) con sus efectos secundarios.</summary>
    public static bool ExecuteAreaDamage(CardExecutor exec, CardSO card, TileClick tile, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (targetOwner == null)
            return false;

        // Tormenta de Arcos afecta todo el tablero aunque se suelte sin casilla puntual.
        if (card.cardName == "Tormenta de Arcos")
        {
            if (!exec.ValidateSourceCanCast(card, owner, sourceUnit))
                return false;
            if (tile == null && GridControler.Instance != null)
                tile = GridControler.Instance.GetTile(sourceUnit.currentCell);
        }
        else
        {
            if (!exec.ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para el ataque en área.", checkRange: true))
                return false;
        }

        Vector2Int center = tile != null ? tile.cellCoords : sourceUnit.currentCell;
        int bonusOnly = exec.CalculateDamage(card, sourceUnit) - card.value;
        if (sourceUnit != null)
        {
            if (sourceUnit.nextAttackBonusDamage > 0)
            {
                bonusOnly += sourceUnit.nextAttackBonusDamage;
                sourceUnit.nextAttackBonusDamage = 0;
            }
            if (IsThunderElement(card.elements) && sourceUnit.nextThunderBonusDamage > 0)
            {
                bonusOnly += sourceUnit.nextThunderBonusDamage;
                sourceUnit.nextThunderBonusDamage = 0;
            }
        }

        bool applyBurnFromBuff = sourceUnit != null && sourceUnit.nextAttackAppliesBurn;
        if (applyBurnFromBuff)
            sourceUnit.nextAttackAppliesBurn = false;

        bool hitAny = false;
        Vector2Int pushDir = GridControler.GetCardinalDirection(sourceUnit.currentCell, center);

        foreach (GameObject unitObj in new List<GameObject>(targetOwner.units))
        {
            if (unitObj == null) continue;
            Unit target = unitObj.GetComponent<Unit>();
            if (target == null || target.health <= 0 || target.IsImmuneToCardEffects()) continue;

            if (!GridControler.IsWithinCardArea(sourceUnit.currentCell, center, target.currentCell, card))
                continue;

            int rawDamage = card.value;
            bool isCenter = target.currentCell == center;

            if (card.cardName == "Bola de Fuego")
                rawDamage = isCenter ? 5 : 3;
            else if (card.cardName == "Meteoro")
                rawDamage = isCenter ? 9 : 5;
            else if (card.cardName == "Lanzamiento de Peña")
                rawDamage = isCenter ? 6 : 2;
            else if (card.cardName == "Tormenta de Arcos")
            {
                bool onBorder = GridControler.Instance != null &&
                                (target.currentCell.x <= 0 || target.currentCell.x >= GridControler.Instance.width - 1 ||
                                 target.currentCell.y <= 0 || target.currentCell.y >= GridControler.Instance.height - 1);
                bool charged = target.ConsumeCharged();
                rawDamage = (onBorder || charged) ? 6 : 4;
            }
            else if (IsThunderElement(card.elements) && target.ConsumeCharged())
            {
                rawDamage += 2;
            }

            target.TakeDamage(Mathf.Max(1, rawDamage + bonusOnly));
            if (applyBurnFromBuff)
                target.ApplyBurn(2, 1);

            if (card.cardName == "Ola Frontal" && target.health > 0)
                exec.StartCoroutine(CardDisplacementEffects.TryPushInDirection(target, pushDir, new PushResult()));

            hitAny = true;
        }

        // Meteoro y Lluvia de Flechas también dejan efecto sobre el terreno aunque se lancen en zona de paso.
        bool leavesTerrain = card.cardName == "Meteoro" || card.cardName == "Lluvia de Flechas";

        if (!hitAny && !leavesTerrain)
        {
            exec.NotifyInvalidAction(owner, "No hay enemigos en el área seleccionada.");
            return false;
        }

        if (card.cardName == "Meteoro" && tile != null)
        {
            foreach (TileClick t in Object.FindObjectsByType<TileClick>())
            {
                if (t != null && GridControler.IsWithinCardArea(sourceUnit.currentCell, center, t.cellCoords, card))
                {
                    t.ClearObstacle();
                    t.ClearTrap();
                }
            }
            SpawnRuntimeZone(card, tile, owner, sourceUnit.currentCell);
        }
        else if (card.cardName == "Lluvia de Flechas" && tile != null)
        {
            SpawnRuntimeZone(card, tile, owner, sourceUnit.currentCell);
        }

        if (tile != null)
            exec.PlayCardEffect(card, tile.transform.position);
        return true;
    }

    /// <summary>Crea una zona temporal en el tablero (usado por Meteoro y Lluvia de Flechas).</summary>
    private static void SpawnRuntimeZone(CardSO card, TileClick tile, PlayerResources owner, Vector2Int originCell)
    {
        GameObject zoneObj = new GameObject($"Zone_{card.cardName}");
        zoneObj.transform.position = tile.transform.position;
        EffectZone zone = zoneObj.AddComponent<EffectZone>();
        zone.Initialize(card, tile, owner, originCell);
    }

    /// <summary>Procesa Quemadura al inicio de turno para todas las unidades del dueño.</summary>
    public static void ProcessTurnStartBurn(PlayerResources owner)
    {
        if (owner == null)
            return;

        Unit[] allUnits = Object.FindObjectsByType<Unit>();
        for (int i = 0; i < allUnits.Length; i++)
        {
            Unit u = allUnits[i];
            if (u != null && u.owner == owner)
                u.ProcessBurnTurn();
        }
    }

    /// <summary>Hace saltar el rayo desde el objetivo principal hacia enemigos cercanos.</summary>
    private static void ChainLightning(Unit primaryTarget, PlayerResources owner, int maxTargets, int chainDamage)
    {
        Unit[] allUnits = Object.FindObjectsByType<Unit>();
        int hits = 0;

        for (int i = 0; i < allUnits.Length && hits < maxTargets; i++)
        {
            Unit u = allUnits[i];
            if (u == null || u == primaryTarget || u.owner == owner || u.IsImmuneToCardEffects())
                continue;

            int dist = Mathf.Abs(u.currentCell.x - primaryTarget.currentCell.x) +
                       Mathf.Abs(u.currentCell.y - primaryTarget.currentCell.y);
            if (dist <= 2)
            {
                int bonus = u.ConsumeCharged() ? 2 : 0;
                u.TakeDamage(chainDamage + bonus);
                hits++;
            }
        }
    }

    /// <summary>Aplica daño eléctrico en las 4 casillas ortogonales adyacentes al centro.</summary>
    private static void ApplyCrossLightning(Vector2Int center, PlayerResources owner, int damage)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Unit[] allUnits = Object.FindObjectsByType<Unit>();

        for (int i = 0; i < allUnits.Length; i++)
        {
            Unit u = allUnits[i];
            if (u == null || u.owner == owner || u.IsImmuneToCardEffects())
                continue;

            for (int d = 0; d < dirs.Length; d++)
            {
                if (u.currentCell == center + dirs[d])
                {
                    int bonus = u.ConsumeCharged() ? 2 : 0;
                    u.TakeDamage(damage + bonus);
                    break;
                }
            }
        }
    }

    /// <summary>Indica si el elemento pertenece a la rama eléctrica (Trueno o Aire).</summary>
    private static bool IsThunderElement(Element elem)
    {
        return elem == Element.Thunder || elem == Element.Air;
    }

    /// <summary>Devuelve el nombre limpio de una unidad sin el sufijo (Clone).</summary>
    private static string CleanName(Unit u)
    {
        return u != null ? u.name.Replace("(Clone)", string.Empty).Trim() : "Unidad";
    }
}
