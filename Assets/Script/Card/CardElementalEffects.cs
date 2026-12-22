using UnityEngine;

/// <summary>
/// Efectos específicos de las cartas de Fuego y Trueno (Quemadura, Cargado, cadenas y áreas especiales).
/// </summary>
public static class CardElementalEffects
{
    /// <summary>Calcula el daño modificado para cartas de Fuego y Trueno según estado y posición.</summary>
    public static int ComputeElementalDamage(CardSO card, Unit target, Unit sourceUnit, int baseDamage)
    {
        if (card == null || target == null)
            return baseDamage;

        int dmg = baseDamage;

        // Fuego: Ascua Veloz (+1 si ya está Quemado)
        if (card.cardName == "Ascua Veloz" && target.IsBurned)
            dmg += 1;

        // Fuego: Avivar el Fuego (4 + turnos restantes de quemadura)
        if (card.cardName == "Avivar el Fuego")
            dmg = 4 + target.ConsumeBurn();

        // Trueno: Disparo Preciso (+1 si está en la misma fila o columna)
        if (card.cardName == "Disparo Preciso" && sourceUnit != null)
        {
            if (target.currentCell.x == sourceUnit.currentCell.x || target.currentCell.y == sourceUnit.currentCell.y)
                dmg += 1;
        }

        // Trueno: Cargado (+2 de daño al recibir golpe de Trueno/Aire)
        if (card.elements == Element.Air && card.cardName != "Flecha Voltaica" && target.ConsumeCharged())
            dmg += 2;

        return dmg;
    }

    /// <summary>Aplica efectos secundarios tras golpear a un objetivo (Quemadura, Cargado, cadenas, aturdimiento).</summary>
    public static void ApplyPostHitEffects(CardSO card, Unit target, PlayerResources owner)
    {
        if (card == null || target == null)
            return;

        if (card.cardName == "Llamarada")
            target.ApplyBurn(2, 1);
        else if (card.cardName == "Flecha Voltaica")
            target.ApplyCharged();
        else if (card.cardName == "Relámpago Encadenado")
            ChainLightning(target, owner, maxTargets: 2, chainDamage: 2);
        else if (card.cardName == "Disparo de Pararrayos")
            ApplyCrossLightning(target.currentCell, owner, damage: 2);
        else if (card.cardName == "Sentencia del Cielo" && target.isCharged)
        {
            target.ConsumeCharged();
            target.Petrify(1);
        }
    }

    /// <summary>Procesa Quemadura al inicio de turno para todas las unidades del dueño.</summary>
    public static void ProcessTurnStartBurn(PlayerResources owner)
    {
        if (owner == null)
            return;

        Unit[] allUnits = Object.FindObjectsByType<Unit>(FindObjectsSortMode.None);
        for (int i = 0; i < allUnits.Length; i++)
        {
            Unit u = allUnits[i];
            if (u != null && u.owner == owner)
                u.ProcessBurnTurn();
        }
    }

    private static void ChainLightning(Unit primaryTarget, PlayerResources owner, int maxTargets, int chainDamage)
    {
        Unit[] allUnits = Object.FindObjectsByType<Unit>(FindObjectsSortMode.None);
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
                u.TakeDamage(chainDamage);
                hits++;
            }
        }
    }

    private static void ApplyCrossLightning(Vector2Int center, PlayerResources owner, int damage)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        Unit[] allUnits = Object.FindObjectsByType<Unit>(FindObjectsSortMode.None);

        for (int i = 0; i < allUnits.Length; i++)
        {
            Unit u = allUnits[i];
            if (u == null || u.owner == owner || u.IsImmuneToCardEffects())
                continue;

            for (int d = 0; d < dirs.Length; d++)
            {
                if (u.currentCell == center + dirs[d])
                {
                    u.TakeDamage(damage);
                    break;
                }
            }
        }
    }
}
