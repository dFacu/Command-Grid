
using System.Collections.Generic;
using UnityEngine;

public class AIAnalyzer
{
    public class AIAttackOption
    {
        public Unit sourceUnit;
        public Unit target;
        public int score;
        public int expectedDamage;
    }

    public AIAttackOption FindBestDamagePlay(
        CardSO card,
        PlayerResources aiOwner,
        PlayerResources playerOwner)
    {
        if (card == null || aiOwner == null || playerOwner == null)
            return null;

        AIAttackOption bestOption = null;

        foreach (GameObject allyObject in aiOwner.units)
        {
            if (allyObject == null)
                continue;

            Unit ally = allyObject.GetComponent<Unit>();

            if (ally == null || !ally.CanAct())
                continue;

            if (ally.owner != aiOwner)
                continue;

            // Comprobar compatibilidad elemental (incluye cartas neutrales Element.None).
            if (!ally.CanUseCardElement(card))
                continue;

            foreach (GameObject enemyObject in playerOwner.units)
            {
                if (enemyObject == null)
                    continue;

                Unit enemy = enemyObject.GetComponent<Unit>();

                if (enemy == null || enemy.owner != playerOwner || enemy.IsImmuneToCardEffects())
                    continue;

                // Comprobar alcance con la misma regla del tablero.
                if (!GridControler.IsCellInCardCastRange(card, ally, enemy.currentCell))
                    continue;
                float distance = GridControler.GetGridDistance(ally.currentCell, enemy.currentCell);

                // Calcular daño incluyendo bonus de zonas y Ascenso.
                int damage = card.value +
                    EffectZone.GetTotalAttackBonus(ally) +
                    ally.GetAscensionDamageBonus();

                // Evaluar esta combinación.
                int score = 30;

                score += damage * 3;

                // Premiar especialmente una eliminación.
                if (enemy.health <= damage)
                {
                    score += 100;
                }

                // Priorizar enemigos con poca vida.
                score += Mathf.Max(0, 20 - enemy.health);

                // Preferir objetivos más cercanos.
                score -= Mathf.RoundToInt(distance * 2);

                if (bestOption == null || score > bestOption.score)
                {
                    bestOption = new AIAttackOption
                    {
                        sourceUnit = ally,
                        target = enemy,
                        score = score,
                        expectedDamage = damage
                    };
                }
            }
        }

        return bestOption;
    }

    public class AIHealOption
    {
        public Unit sourceUnit;
        public Unit target;
        public int score;
        public int actualHeal;
    }

    public AIHealOption FindBestHealPlay(
    CardSO card,
    PlayerResources aiOwner)
    {
        if (card == null || aiOwner == null)
            return null;

        AIHealOption bestOption = null;

        foreach (GameObject sourceObject in aiOwner.units)
        {
            if (sourceObject == null) continue;

            Unit source = sourceObject.GetComponent<Unit>();

            if (source == null || !source.CanAct())
                continue;

            if (!source.CanUseCardElement(card))
                continue;

            foreach (GameObject targetObject in aiOwner.units)
            {
                if (targetObject == null) continue;

                Unit target = targetObject.GetComponent<Unit>();

                if (target == null || target.IsImmuneToCardEffects())
                    continue;

                // No tiene sentido curar una unidad con vida completa.
                int missingHealth = target.maxHealth - target.health;

                if (missingHealth <= 0)
                    continue;

                // Comprobar alcance con la misma regla del tablero.
                if (!GridControler.IsCellInCardCastRange(card, source, target.currentCell))
                    continue;
                float distance = GridControler.GetGridDistance(source.currentCell, target.currentCell);

                // Calcular curación real, sin superar la vida máxima.
                int actualHeal = Mathf.Min(
                    card.value,
                    missingHealth
                );

                float missingRatio =
                    (float)missingHealth / target.maxHealth;

                // Evaluación estratégica.
                int score = 0;

                score += actualHeal * 4;
                score += Mathf.RoundToInt(missingRatio * 40);
                score -= Mathf.RoundToInt(distance * 2);

                if (bestOption == null || score > bestOption.score)
                {
                    bestOption = new AIHealOption
                    {
                        sourceUnit = source,
                        target = target,
                        score = score,
                        actualHeal = actualHeal
                    };
                }
            }
        }

        return bestOption;
    }

    public class AIShieldOption
    {
        public Unit sourceUnit;
        public Unit target;
        public int score;
    }

    public AIShieldOption FindBestShieldPlay(
    CardSO card,
    PlayerResources aiOwner,
    PlayerResources playerOwner)
    {
        if (card == null || aiOwner == null || playerOwner == null)
            return null;

        AIShieldOption bestOption = null;

        foreach (GameObject sourceObject in aiOwner.units)
        {
            if (sourceObject == null) continue;

            Unit source = sourceObject.GetComponent<Unit>();

            if (source == null || !source.CanAct())
                continue;

            // Comprobar compatibilidad elemental.
            if (!source.CanUseCardElement(card))
                continue;

            foreach (GameObject targetObject in aiOwner.units)
            {
                if (targetObject == null) continue;

                Unit target = targetObject.GetComponent<Unit>();

                if (target == null || target.IsImmuneToCardEffects())
                    continue;

                // Comprobar alcance entre quien aplica el escudo
                // y quien lo recibe.
                if (!GridControler.IsCellInCardCastRange(card, source, target.currentCell))
                    continue;
                float distance = GridControler.GetGridDistance(source.currentCell, target.currentCell);

                // Calcular qué tan vulnerable está la unidad.
                float missingHealthRatio =
                    (float)(target.maxHealth - target.health)
                    / target.maxHealth;

                // Cuanto más escudo tenga, menor será la prioridad.
                float existingShieldRatio =
                    (float)target.shield / target.maxHealth;

                // Buscar enemigos cercanos.
                float nearestEnemyDistance = float.MaxValue;

                foreach (GameObject enemyObject in playerOwner.units)
                {
                    if (enemyObject == null) continue;

                    Unit enemy = enemyObject.GetComponent<Unit>();

                    if (enemy == null)
                        continue;

                    float enemyDistance = Vector2.Distance(target.currentCell, enemy.currentCell);

                    if (enemyDistance < nearestEnemyDistance)
                        nearestEnemyDistance = enemyDistance;
                }

                int score = 0;

                // Prioridad por vida faltante.
                score += Mathf.RoundToInt(missingHealthRatio * 50);

                // Prioridad por cercanía al enemigo.
                if (nearestEnemyDistance <= 1.5f)
                    score += 35;
                else if (nearestEnemyDistance <= 3f)
                    score += 20;
                else if (nearestEnemyDistance <= 5f)
                    score += 10;

                // El escudo existente reduce la prioridad.
                score -= Mathf.RoundToInt(existingShieldRatio * 40);

                // Penalizar ligeramente la distancia de aplicación.
                score -= Mathf.RoundToInt(distance * 2);

                // No desperdiciar la carta sobre una unidad
                // que ya está muy protegida.
                if (target.shield >= card.value * 2)
                    score -= 40;

                if (bestOption == null || score > bestOption.score)
                {
                    bestOption = new AIShieldOption
                    {
                        sourceUnit = source,
                        target = target,
                        score = score
                    };
                }
            }
        }

        return bestOption;
    }

    public class AIAreaOption
    {
        public Unit sourceUnit;
        public TileClick targetTile;
        public int score;
        public int enemiesHit;
        public int enemiesKilled;
    }

    public AIAreaOption FindBestDamageAreaPlay(
    CardSO card,
    PlayerResources aiOwner,
    PlayerResources playerOwner)
    {
        if (card == null || aiOwner == null || playerOwner == null)
            return null;

        if (GridControler.Instance == null)
            return null;

        AIAreaOption bestOption = null;

        int width = GridControler.Instance.width;
        int height = GridControler.Instance.height;

        foreach (GameObject sourceObject in aiOwner.units)
        {
            if (sourceObject == null) continue;

            Unit source = sourceObject.GetComponent<Unit>();

            if (source == null || !source.CanAct())
                continue;

            // Compatibilidad elemental.
            if (!source.CanUseCardElement(card))
                continue;

            // Analizar todas las casillas del tablero como centro del área.
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector2Int center = new Vector2Int(x, y);

                    TileClick tile = GridControler.Instance.GetTile(center);

                    if (tile == null)
                        continue;

                    // Comprobar distancia entre la unidad y el centro del área.
                    if (!GridControler.IsCellInCardCastRange(card, source, tile.cellCoords))
                        continue;
                    float distance = GridControler.GetGridDistance(source.currentCell, tile.cellCoords);

                    // Obtener las casillas afectadas usando tu sistema actual.
                    List<TileClick> affectedTiles =
                        GridControler.Instance.GetAreaTiles(
                            center,
                            card.areaShape,
                            card.areaSize
                        );

                    if (affectedTiles == null || affectedTiles.Count == 0)
                        continue;

                    int enemiesHit = 0;
                    int enemiesKilled = 0;

                    foreach (GameObject enemyObject in playerOwner.units)
                    {
                        if (enemyObject == null) continue;

                        Unit enemy = enemyObject.GetComponent<Unit>();

                        if (enemy == null || enemy.IsImmuneToCardEffects())
                            continue;

                        // Comprobar si el enemigo está dentro del área.
                        bool insideArea = false;

                        foreach (TileClick affectedTile in affectedTiles)
                        {
                            if (affectedTile != null &&
                                affectedTile.cellCoords == enemy.currentCell)
                            {
                                insideArea = true;
                                break;
                            }
                        }

                        if (!insideArea)
                            continue;

                        enemiesHit++;

                        int areaDamage = card.value +
                            EffectZone.GetTotalAttackBonus(source) +
                            source.GetAscensionDamageBonus();

                        if (enemy.health <= areaDamage)
                            enemiesKilled++;
                    }

                    // No utilizar la carta si no alcanza a ningún enemigo.
                    if (enemiesHit == 0)
                        continue;

                    int score = 0;

                    // Premiar la cantidad de enemigos alcanzados.
                    score += enemiesHit * 50;

                    // Premiar especialmente las eliminaciones.
                    score += enemiesKilled * 100;

                    // Priorizar ligeramente los centros más cercanos.
                    score -= Mathf.RoundToInt(distance * 2);

                    if (bestOption == null || score > bestOption.score)
                    {
                        bestOption = new AIAreaOption
                        {
                            sourceUnit = source,
                            targetTile = tile,
                            score = score,
                            enemiesHit = enemiesHit,
                            enemiesKilled = enemiesKilled
                        };
                    }
                }
            }
        }

        return bestOption;
    }

    public class AISpawnOption
    {
        public TileClick tile;
        public int score;
    }

    public AISpawnOption FindBestSpawnPlay(
    CardSO card,
    PlayerResources aiOwner,
    PlayerResources playerOwner)
    {
        if (card == null || card.prefab == null ||
            aiOwner == null || playerOwner == null ||
            GridControler.Instance == null)
            return null;

        // Comprobar que el prefab tenga el componente Unit.
        Unit prefabUnit = card.prefab.GetComponent<Unit>();

        if (prefabUnit == null)
        {
            Debug.LogWarning(
                $"IA: El prefab de {card.cardName} no tiene componente Unit."
            );
            return null;
        }

        AISpawnOption bestOption = null;

        GridControler grid = GridControler.Instance;

        for (int x = 0; x < grid.width; x++)
        {
            for (int y = 0; y < grid.height; y++)
            {
                TileClick tile = grid.GetTile(new Vector2Int(x, y));

                if (tile == null || !tile.IsFree() || tile.hasTrap)
                    continue;

                if (!grid.CanSpawnUnitAt(tile.cellCoords, aiOwner))
                    continue;

                Vector2Int candidateCell = tile.cellCoords;

                int nearestEnemyDistance = int.MaxValue;
                int nearestAllyDistance = int.MaxValue;

                // Buscar el enemigo más cercano a esta posición.
                foreach (GameObject enemyObject in playerOwner.units)
                {
                    if (enemyObject == null) continue;

                    Unit enemy = enemyObject.GetComponent<Unit>();

                    if (enemy == null) continue;

                    int distance =
                        Mathf.Abs(candidateCell.x - enemy.currentCell.x) +
                        Mathf.Abs(candidateCell.y - enemy.currentCell.y);

                    nearestEnemyDistance =
                        Mathf.Min(nearestEnemyDistance, distance);
                }

                // Buscar el aliado más cercano.
                foreach (GameObject allyObject in aiOwner.units)
                {
                    if (allyObject == null) continue;

                    Unit ally = allyObject.GetComponent<Unit>();

                    if (ally == null) continue;

                    int distance =
                        Mathf.Abs(candidateCell.x - ally.currentCell.x) +
                        Mathf.Abs(candidateCell.y - ally.currentCell.y);

                    nearestAllyDistance =
                        Mathf.Min(nearestAllyDistance, distance);
                }

                int score = 0;

                // 1. Preferir posiciones cercanas a los enemigos.
                if (nearestEnemyDistance != int.MaxValue)
                {
                    score += Mathf.Max(
                        0,
                        30 - nearestEnemyDistance * 4
                    );
                }

                // 2. Mantener cierta cercanía con los aliados,
                // evitando colocar unidades demasiado aisladas.
                if (nearestAllyDistance != int.MaxValue)
                {
                    score += Mathf.Max(
                        0,
                        15 - nearestAllyDistance * 3
                    );
                }

                // 3. Si la unidad tiene mucha vida, puede ocupar
                // posiciones más avanzadas.
                if (nearestEnemyDistance <= 2 &&
                    prefabUnit.maxHealth >= 15)
                {
                    score += 10;
                }

                if (bestOption == null || score > bestOption.score)
                {
                    bestOption = new AISpawnOption
                    {
                        tile = tile,
                        score = score
                    };
                }
            }
        }

        return bestOption;
    }

    public class AIPetrifyOption
    {
        public int score;
        public int enemiesAffected;
        public List<Unit> targets = new List<Unit>();
    }

    public AIPetrifyOption FindBestPetrifyPlay(
    CardSO card,
    PlayerResources aiOwner,
    PlayerResources playerOwner)
    {
        if (card == null || aiOwner == null || playerOwner == null)
            return null;

        AIPetrifyOption option = new AIPetrifyOption();

        foreach (GameObject enemyObject in playerOwner.units)
        {
            if (enemyObject == null) continue;

            Unit enemy = enemyObject.GetComponent<Unit>();

            if (enemy == null || enemy.isPetrified || enemy.IsImmuneToCardEffects())
                continue;

            float nearestAllyDistance = float.MaxValue;

            foreach (GameObject allyObject in aiOwner.units)
            {
                if (allyObject == null) continue;

                Unit ally = allyObject.GetComponent<Unit>();

                if (ally == null)
                    continue;

                float distance = Vector2.Distance(enemy.currentCell, ally.currentCell);

                nearestAllyDistance = Mathf.Min(
                    nearestAllyDistance,
                    distance
                );
            }

            int score = 0;

            // Priorizar enemigos que están cerca de nuestros aliados.
            if (nearestAllyDistance <= 1.5f)
                score += 35;
            else if (nearestAllyDistance <= 3f)
                score += 25;
            else if (nearestAllyDistance <= 5f)
                score += 15;

            // Una unidad con mucha vida puede seguir siendo
            // una amenaza durante más tiempo.
            float healthRatio = (float)enemy.health / enemy.maxHealth;
            score += Mathf.RoundToInt(healthRatio * 20);

            // Un enemigo con escudo puede ser más difícil de eliminar,
            // por lo que inmovilizarlo puede ser conveniente.
            if (enemy.shield > 0)
                score += 5;

            option.score += score;
            option.targets.Add(enemy);
        }

        option.enemiesAffected = option.targets.Count;

        if (option.enemiesAffected == 0)
            return null;

        // Premiar las cartas que afectan a varios enemigos.
        option.score += option.enemiesAffected * 30;

        return option;
    }

    public class AITrapOption
    {
        public Unit sourceUnit;
        public TileClick targetTile;
        public int score;
    }

    public AITrapOption FindBestTrapPlay(CardSO card, PlayerResources aiOwner, PlayerResources playerOwner)
    {
        if (card == null || aiOwner == null || playerOwner == null || GridControler.Instance == null)
            return null;

        GridControler grid = GridControler.Instance;
        AITrapOption best = null;

        foreach (GameObject sourceObj in aiOwner.units)
        {
            if (sourceObj == null) continue;
            Unit source = sourceObj.GetComponent<Unit>();
            if (source == null || !source.CanAct() || !source.CanUseCardElement(card)) continue;

            bool globalRange = EffectZone.IsUnitInsideEarthBastion(source);

            for (int x = 0; x < grid.width; x++)
            {
                for (int y = 0; y < grid.height; y++)
                {
                    TileClick tile = grid.GetTile(new Vector2Int(x, y));
                    if (tile == null || !tile.IsFree() || tile.hasTrap) continue;

                    if (!GridControler.IsCellInCardCastRange(card, source, tile.cellCoords)) continue;

                    float minEnemyDist = float.MaxValue;
                    foreach (GameObject eObj in playerOwner.units)
                    {
                        if (eObj == null) continue;
                        Unit eu = eObj.GetComponent<Unit>();
                        if (eu == null) continue;
                        minEnemyDist = Mathf.Min(minEnemyDist, Vector2.Distance(tile.cellCoords, eu.currentCell));
                    }

                    if (minEnemyDist > 3.5f) continue;

                    int score = 25 + Mathf.RoundToInt((4f - minEnemyDist) * 12f);
                    if (best == null || score > best.score)
                    {
                        best = new AITrapOption { sourceUnit = source, targetTile = tile, score = score };
                    }
                }
            }
        }

        return best;
    }

    public class AITeamHealOption
    {
        public Unit sourceUnit;
        public int score;
    }

    public AITeamHealOption FindBestTeamHealPlay(CardSO card, PlayerResources aiOwner)
    {
        if (card == null || aiOwner == null) return null;

        Unit bestSource = null;
        foreach (GameObject obj in aiOwner.units)
        {
            if (obj == null) continue;
            Unit u = obj.GetComponent<Unit>();
            if (u != null && u.CanAct() && u.CanUseCardElement(card))
            {
                bestSource = u;
                break;
            }
        }

        if (bestSource == null) return null;

        int totalHealing = 0;
        int damagedCount = 0;
        foreach (GameObject obj in aiOwner.units)
        {
            if (obj == null) continue;
            Unit ally = obj.GetComponent<Unit>();
            if (ally == null || ally.IsImmuneToCardEffects()) continue;

            int missing = ally.maxHealth - ally.health;
            if (missing > 0)
            {
                damagedCount++;
                totalHealing += Mathf.Min(card.value, missing);
            }
        }

        if (totalHealing < 3 && damagedCount < 2)
            return null;

        return new AITeamHealOption
        {
            sourceUnit = bestSource,
            score = 20 + totalHealing * 6 + damagedCount * 15
        };
    }

    public class AIUnitTargetOption
    {
        public Unit sourceUnit;
        public Unit target;
        public int score;
    }

    public AIUnitTargetOption FindBestAscensionPlay(CardSO card, PlayerResources aiOwner)
    {
        if (card == null || aiOwner == null) return null;

        AIUnitTargetOption best = null;
        foreach (GameObject sObj in aiOwner.units)
        {
            if (sObj == null) continue;
            Unit source = sObj.GetComponent<Unit>();
            if (source == null || !source.CanAct() || !source.CanUseCardElement(card)) continue;

            foreach (GameObject tObj in aiOwner.units)
            {
                if (tObj == null) continue;
                Unit target = tObj.GetComponent<Unit>();
                if (target == null || target.IsImmuneToCardEffects() || target.hasAscension) continue;
                if (target.GetComponent<Commander>() != null) continue;
                if (!GridControler.IsCellInCardCastRange(card, source, target.currentCell)) continue;

                int score = 35 + target.health * 2;
                if (best == null || score > best.score)
                    best = new AIUnitTargetOption { sourceUnit = source, target = target, score = score };
            }
        }
        return best;
    }

    public AIUnitTargetOption FindBestBulwarkPlay(CardSO card, PlayerResources aiOwner, PlayerResources playerOwner)
    {
        if (card == null || aiOwner == null || playerOwner == null) return null;

        AIUnitTargetOption best = null;
        foreach (GameObject sObj in aiOwner.units)
        {
            if (sObj == null) continue;
            Unit source = sObj.GetComponent<Unit>();
            if (source == null || !source.CanAct() || !source.CanUseCardElement(card)) continue;

            foreach (GameObject eObj in playerOwner.units)
            {
                if (eObj == null) continue;
                Unit target = eObj.GetComponent<Unit>();
                if (target == null || target.IsImmuneToCardEffects() || target.isPetrified) continue;
                if (!GridControler.IsCellInCardCastRange(card, source, target.currentCell)) continue;

                int score = 40 + (target.hasAscension ? 35 : 0) + target.health;
                if (best == null || score > best.score)
                    best = new AIUnitTargetOption { sourceUnit = source, target = target, score = score };
            }
        }
        return best;
    }

    public class AITerrainOption
    {
        public Unit sourceUnit;
        public TileClick targetTile;
        public int score;
        public int alliesBenefited;
        public int enemiesAffected;
    }

    public AITerrainOption FindBestTerrainPlay(
    CardSO card,
    PlayerResources aiOwner,
    PlayerResources playerOwner)
    {
        if (card == null || card.prefab == null ||
            aiOwner == null || playerOwner == null ||
            GridControler.Instance == null)
            return null;

        AITerrainOption bestOption = null;

        GridControler grid = GridControler.Instance;

        // Recorremos las unidades aliadas que pueden lanzar la carta.
        foreach (GameObject sourceObject in aiOwner.units)
        {
            if (sourceObject == null)
                continue;

            Unit source = sourceObject.GetComponent<Unit>();

            if (source == null || source.isPetrified)
                continue;

            if (!source.CanUseCardElement(card))
                continue;

            // Recorremos todas las casillas del tablero.
            for (int x = 0; x < grid.width; x++)
            {
                for (int y = 0; y < grid.height; y++)
                {
                    TileClick tile = grid.GetTile(new Vector2Int(x, y));

                    if (tile == null)
                        continue;

                    if (!GridControler.IsCellInCardCastRange(card, source, tile.cellCoords))
                        continue;

                    float distance = GridControler.GetGridDistance(source.currentCell, tile.cellCoords);
                    int score = 0;
                    int alliesBenefited = 0;
                    int enemiesAffected = 0;

                    // Calculamos el radio de la zona.
                    int radius = Mathf.Max(0, (card.areaSize - 1) / 2);

                    // Evaluamos las unidades aliadas.
                    foreach (GameObject allyObject in aiOwner.units)
                    {
                        if (allyObject == null)
                            continue;

                        Unit ally = allyObject.GetComponent<Unit>();

                        if (ally == null)
                            continue;

                        int dx = Mathf.Abs(ally.currentCell.x - tile.cellCoords.x);
                        int dy = Mathf.Abs(ally.currentCell.y - tile.cellCoords.y);

                        if (dx > radius || dy > radius)
                            continue;

                        // La zona beneficia al elemento favorecido o a todos (Nexus).
                        if (card.effectForFavoredElement == ZoneEffectType.AttackBonus &&
                            ally.HasElement == card.favoredElement)
                        {
                            score += 40;
                            alliesBenefited++;
                        }
                        else if (card.effectForFavoredElement == ZoneEffectType.Heal &&
                                 ally.HasElement == card.favoredElement)
                        {
                            score += ally.health < ally.maxHealth ? 40 : 15;
                            alliesBenefited++;
                        }
                        else if (card.effectForFavoredElement == ZoneEffectType.Shield &&
                                 ally.HasElement == card.favoredElement)
                        {
                            score += 35;
                            alliesBenefited++;
                        }
                        else if (card.effectForFavoredElement == ZoneEffectType.ManaDiscount)
                        {
                            score += 35;
                            alliesBenefited++;
                        }

                        // La zona perjudica a los demás elementos si el aliado no es del elemento favorecido.
                        if (card.effectForOtherElements == ZoneEffectType.ReduceMovement &&
                            ally.HasElement != card.favoredElement)
                        {
                            score -= 25;
                        }
                        else if (card.effectForOtherElements == ZoneEffectType.DamageOnMove &&
                                 ally.HasElement != card.favoredElement)
                        {
                            score -= 20;
                        }
                    }

                    // Evaluamos las unidades enemigas.
                    foreach (GameObject enemyObject in playerOwner.units)
                    {
                        if (enemyObject == null)
                            continue;

                        Unit enemy = enemyObject.GetComponent<Unit>();

                        if (enemy == null || enemy.IsImmuneToCardEffects())
                            continue;

                        int dx = Mathf.Abs(enemy.currentCell.x - tile.cellCoords.x);
                        int dy = Mathf.Abs(enemy.currentCell.y - tile.cellCoords.y);

                        if (dx > radius || dy > radius)
                            continue;

                        // Evitamos beneficiar a los enemigos (el Nexus solo beneficia a su dueño).
                        if ((card.effectForFavoredElement == ZoneEffectType.AttackBonus ||
                             card.effectForFavoredElement == ZoneEffectType.Heal ||
                             card.effectForFavoredElement == ZoneEffectType.Shield) &&
                            enemy.HasElement == card.favoredElement)
                        {
                            score -= 40;
                        }

                        // Penalizar el movimiento o dañar al moverse al enemigo es beneficioso.
                        if ((card.effectForOtherElements == ZoneEffectType.ReduceMovement ||
                             card.effectForOtherElements == ZoneEffectType.DamageOnMove) &&
                            enemy.HasElement != card.favoredElement)
                        {
                            score += 35;
                            enemiesAffected++;
                        }
                    }

                    // Penalizamos ligeramente las zonas muy alejadas de la fuente.
                    score -= Mathf.RoundToInt(distance * 2);

                    if (bestOption == null || score > bestOption.score)
                    {
                        bestOption = new AITerrainOption
                        {
                            sourceUnit = source,
                            targetTile = tile,
                            score = score,
                            alliesBenefited = alliesBenefited,
                            enemiesAffected = enemiesAffected
                        };
                    }
                }
            }
        }

        // Si no existe ningún beneficio estratégico, no usamos la carta.
        if (bestOption == null || bestOption.score <= 0)
            return null;

        return bestOption;
    }
}
