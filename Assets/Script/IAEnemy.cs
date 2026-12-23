using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static AIAnalyzer;

public class IAEnemy : MonoBehaviour
{
    public static IAEnemy Instance;
    public AIAnalyzer aiAnalyzer;

    public List<CardSO> hand = new List<CardSO>();
    public AIDeckManager deckManager;
    public int maxHandSize = 6;
    public int currentMana = 0;
    public int maxMana = 3;
    public float playDelay = 0.5f;

    public TextMeshProUGUI textPoint;
    public TextMeshProUGUI textLifeComander;

    private bool lastCardPlayed;

    void Awake()
    {
        Instance = this;
        aiAnalyzer = new AIAnalyzer();
    }

    private void Update()
    {
        if (Manager.Instance == null || Manager.Instance.enemy == null)
            return;

        currentMana = Manager.Instance.enemy.currentPoints;

        if (textPoint != null)
        {
            textPoint.text = currentMana.ToString();
        }

        if (textLifeComander != null)
        {
            Unit commander = Manager.Instance.enemy.GetCommanderUnit();
            textLifeComander.text = commander != null ? commander.health.ToString() : "0";
        }
    }

    /// <summary>Inicializa el mazo de la IA y roba su mano inicial según el modo o dificultad activa.</summary>
    public void InitPlayer(List<CardSO> startingDeck, int initialHandCards = 4)
    {
        if (deckManager == null || startingDeck == null)
            return;

        // Copiar y validar el mazo inicial con las reglas oficiales de mazo.
        deckManager.allCards = new List<CardSO>(startingDeck);
        deckManager.InitializeDeck();

        // Limpiar mano
        hand.Clear();

        // Robar cartas iniciales
        int drawCount = Mathf.Clamp(initialHandCards, 1, maxHandSize);
        for (int i = 0; i < drawCount; i++)
        {
            CardSO card = deckManager.DrawCard();
            if (card != null)
                hand.Add(card);
        }

        Debug.Log($"IA inicializada ({deckManager.deck.Count} cartas en mazo, {hand.Count} en mano).");
    }

    public void PlayTurn()
    {
        if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
            return;

        if (Manager.Instance != null && Manager.Instance.enemy != null)
        {
            currentMana = Manager.Instance.enemy.currentPoints;
        }

        if (deckManager != null && hand.Count < maxHandSize)
        {
            CardSO drawn = deckManager.DrawCard();
            if (drawn != null) hand.Add(drawn);
        }

        StartCoroutine(PlayTurnRoutine());
    }

    private IEnumerator PlayCardRoutine(CardSO card)
    {
        lastCardPlayed = false;

        if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
            yield break;

        TileClick tile = null;
        Unit target = null;
        Unit sourceUnit = null;

        switch (card.effectType)
        {
            case EffectType.SpawnUnit:
                {
                    AIAnalyzer.AISpawnOption spawn =
                        aiAnalyzer.FindBestSpawnPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (spawn == null)
                    {
                        Debug.LogWarning("IA: No encontró una posición para invocar.");
                        yield break;
                    }

                    tile = spawn.tile;

                    Debug.Log(
                        $"IA: Invocará {card.cardName} en {tile.cellCoords}. " +
                        $"Score: {spawn.score}"
                    );
                    break;
                }

            case EffectType.Damage:
                {
                    AIAnalyzer.AIAttackOption attack =
                        aiAnalyzer.FindBestDamagePlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (attack == null)
                    {
                        Debug.LogWarning("IA: No encontró un ataque conveniente.");
                        yield break;
                    }

                    sourceUnit = attack.sourceUnit;
                    target = attack.target;

                    Debug.Log(
                        $"IA eligió atacar con {sourceUnit.name} " +
                        $"a {target.name}. " +
                        $"Daño esperado: {attack.expectedDamage} | " +
                        $"Puntuación: {attack.score}"
                    );
                    break;
                }

            case EffectType.Heal:
                {
                    AIAnalyzer.AIHealOption heal =
                        aiAnalyzer.FindBestHealPlay(
                            card,
                            Manager.Instance.enemy
                        );

                    if (heal == null)
                    {
                        Debug.LogWarning("IA: No encontró una unidad para curar.");
                        yield break;
                    }

                    target = heal.target;
                    sourceUnit = heal.sourceUnit;

                    Debug.Log(
                        $"IA: {sourceUnit.name} cura a {target.name} " +
                        $"por {heal.actualHeal} puntos. Score: {heal.score}"
                    );
                    break;
                }

            case EffectType.Shield:
                {
                    AIAnalyzer.AIShieldOption shield =
                        aiAnalyzer.FindBestShieldPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (shield == null)
                    {
                        Debug.LogWarning("IA: No encontró una unidad para proteger.");
                        yield break;
                    }

                    target = shield.target;
                    sourceUnit = shield.sourceUnit;

                    Debug.Log(
                        $"IA: {sourceUnit.name} aplica escudo a {target.name}. " +
                        $"Escudo actual: {target.shield} | Score: {shield.score}"
                    );
                    break;
                }

            case EffectType.DamageArea:
                {
                    AIAnalyzer.AIAreaOption area =
                        aiAnalyzer.FindBestDamageAreaPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (area == null)
                    {
                        Debug.LogWarning("IA: No encontró un área válida para atacar.");
                        yield break;
                    }

                    tile = area.targetTile;
                    sourceUnit = area.sourceUnit;

                    Debug.Log(
                        $"IA: {sourceUnit.name} lanza un ataque de área en " +
                        $"{tile.cellCoords}. Enemigos alcanzados: {area.enemiesHit} | " +
                        $"Eliminaciones posibles: {area.enemiesKilled} | " +
                        $"Score: {area.score}"
                    );
                    break;
                }

            case EffectType.Petrify:
                {
                    AIAnalyzer.AIPetrifyOption petrify =
                        aiAnalyzer.FindBestPetrifyPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (petrify == null)
                    {
                        Debug.LogWarning("IA: No hay enemigos para petrificar.");
                        yield break;
                    }

                    Debug.Log(
                        $"IA: Utilizará Petrify sobre {petrify.enemiesAffected} enemigos. " +
                        $"Score: {petrify.score}"
                    );
                    break;
                }

            case EffectType.Terrain:
                {
                    AITerrainOption terrain = aiAnalyzer.FindBestTerrainPlay(
                        card,
                        Manager.Instance.enemy,
                        Manager.Instance.player
                    );

                    if (terrain == null)
                        yield break;

                    tile = terrain.targetTile;
                    sourceUnit = terrain.sourceUnit;

                    Debug.Log(
                        $"IA: colocando terreno en {tile.cellCoords}. " +
                        $"Aliados beneficiados: {terrain.alliesBenefited}. " +
                        $"Enemigos afectados: {terrain.enemiesAffected}."
                    );
                    break;
                }

            case EffectType.Trap:
                {
                    AIAnalyzer.AITrapOption trap = aiAnalyzer.FindBestTrapPlay(
                        card,
                        Manager.Instance.enemy,
                        Manager.Instance.player
                    );
                    if (trap == null) yield break;
                    tile = trap.targetTile;
                    sourceUnit = trap.sourceUnit;
                    break;
                }

            case EffectType.TeamHeal:
                {
                    AIAnalyzer.AITeamHealOption tHeal = aiAnalyzer.FindBestTeamHealPlay(card, Manager.Instance.enemy);
                    if (tHeal == null) yield break;
                    sourceUnit = tHeal.sourceUnit;
                    break;
                }

            case EffectType.Ascension:
                {
                    AIAnalyzer.AIUnitTargetOption asc = aiAnalyzer.FindBestAscensionPlay(card, Manager.Instance.enemy);
                    if (asc == null) yield break;
                    sourceUnit = asc.sourceUnit;
                    target = asc.target;
                    break;
                }

            case EffectType.AbsoluteBulwark:
                {
                    AIAnalyzer.AIUnitTargetOption bulwark = aiAnalyzer.FindBestBulwarkPlay(card, Manager.Instance.enemy, Manager.Instance.player);
                    if (bulwark == null) yield break;
                    sourceUnit = bulwark.sourceUnit;
                    target = bulwark.target;
                    break;
                }
        }

        bool success = CardExecutor.Instance.PlayExecuter(
            card,
            tile,
            target,
            Manager.Instance.enemy,
            Manager.Instance.player,
            sourceUnit
        );

        if (success)
        {
            int finalCost = sourceUnit != null
                ? sourceUnit.GetCardCost(card)
                : card.cost;

            Manager.Instance.enemy.SpendPoints(finalCost);
            currentMana = Manager.Instance.enemy.currentPoints;

            // Registrar las pasivas después de ejecutar correctamente.
            if (sourceUnit != null)
            {
                sourceUnit.RegisterElementalCard(card);
                EffectZone.RegisterNexusCardUse(sourceUnit, card);
            }

            if (deckManager != null)
                deckManager.Discard(card);

            hand.Remove(card);

            lastCardPlayed = true;

            Debug.Log(
                $"IA ejecutó correctamente: {card.cardName}. " +
                $"Coste pagado: {finalCost}. Maná restante: {currentMana}"
            );
            string enemyName = string.IsNullOrEmpty(Manager.Instance.enemy.ownerName)
                ? "Rival"
                : Manager.Instance.enemy.ownerName;
            BattleLogUI.Log($"{enemyName} jugó {card.cardName}.", BattleLogUI.LogCategory.Enemy);

            if (EnemyCardPreviewUI.Instance != null || FindAnyObjectByType<EnemyCardPreviewUI>(FindObjectsInactive.Include) != null)
            {
                yield return StartCoroutine(EnemyCardPreviewUI.ShowCardRoutine(card, enemyName, 1.15f));
                yield return new WaitForSeconds(Mathf.Max(0.15f, playDelay - 0.55f));
                yield break;
            }
        }

        yield return new WaitForSeconds(playDelay);
    }

    private IEnumerator PlayTurnRoutine()
    {
        yield return new WaitForSeconds(0.3f);

        if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
            yield break;

        // Primero mover las unidades.
        yield return StartCoroutine(MoveUnitsRoutine());

        // Después comenzar a jugar cartas.
        HashSet<CardSO> failedCardsThisTurn = new HashSet<CardSO>();
        bool keepTrying = true;
        int safety = 0;

        while (keepTrying && safety < 10)
        {
            if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
                yield break;

            keepTrying = false;
            CardSO best = null;
            int bestScore = int.MinValue;

            currentMana = Manager.Instance.enemy.currentPoints;

            foreach (CardSO card in hand)
            {
                if (card == null || failedCardsThisTurn.Contains(card))
                    continue;

                if (!CanPlayCard(card))
                    continue;

                int score = EvaluateCard(card);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = card;
                }
            }

            if (best != null && bestScore > int.MinValue)
            {
                Debug.Log(
                    $"IA eligió: {best.cardName} | " +
                    $"Efecto: {best.effectType} | " +
                    $"Coste: {best.cost} | Maná: {currentMana}"
                );

                yield return StartCoroutine(PlayCardRoutine(best));

                if (!lastCardPlayed)
                {
                    failedCardsThisTurn.Add(best);
                }

                // Seguir evaluando el resto de la mano aunque una carta puntual haya fallado.
                keepTrying = true;
            }

            safety++;
            yield return new WaitForSeconds(playDelay);
        }

        if (TurnManager.Instance != null && !TurnManager.Instance.IsGameOver)
        {
            // Cuando termina realmente su turno → avisa al TurnManager
            TurnManager.Instance.EndEnemyTurn();
        }
    }

    private bool CanPlayCard(CardSO card)
    {
        if (card == null)
            return false;

        Unit sourceUnit = GetSourceUnitForCard(card);

        int finalCost = sourceUnit != null
            ? sourceUnit.GetCardCost(card)
            : card.cost;

        int manaAvailable = Manager.Instance != null && Manager.Instance.enemy != null
            ? Manager.Instance.enemy.currentPoints
            : currentMana;

        if (finalCost > manaAvailable)
            return false;

        switch (card.effectType)
        {
            case EffectType.SpawnUnit:
                return aiAnalyzer.FindBestSpawnPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.Damage:
                return aiAnalyzer.FindBestDamagePlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.Heal:
                return aiAnalyzer.FindBestHealPlay(card, Manager.Instance.enemy) != null;

            case EffectType.Shield:
                return aiAnalyzer.FindBestShieldPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.DamageArea:
                return aiAnalyzer.FindBestDamageAreaPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.Petrify:
                return aiAnalyzer.FindBestPetrifyPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.Terrain:
                return aiAnalyzer.FindBestTerrainPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.Trap:
                return aiAnalyzer.FindBestTrapPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            case EffectType.TeamHeal:
                return aiAnalyzer.FindBestTeamHealPlay(card, Manager.Instance.enemy) != null;

            case EffectType.Ascension:
                return aiAnalyzer.FindBestAscensionPlay(card, Manager.Instance.enemy) != null;

            case EffectType.AbsoluteBulwark:
                return aiAnalyzer.FindBestBulwarkPlay(card, Manager.Instance.enemy, Manager.Instance.player) != null;

            // Efectos aún sin selector táctico en IA (Knockback, Teleport, Buff, Debuff).
            default:
                return false;
        }
    }

    private int EvaluateCard(CardSO card)
    {
        int score = 0;

        switch (card.effectType)
        {
            case EffectType.Damage:
                {
                    AIAnalyzer.AIAttackOption attack =
                        aiAnalyzer.FindBestDamagePlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (attack == null)
                        return int.MinValue;

                    score += attack.score;
                    break;
                }

            case EffectType.SpawnUnit:
                {
                    AIAnalyzer.AISpawnOption spawn =
                        aiAnalyzer.FindBestSpawnPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (spawn == null)
                        return int.MinValue;

                    score += 25 + spawn.score;
                    break;
                }

            case EffectType.Heal:
                {
                    AIAnalyzer.AIHealOption heal =
                        aiAnalyzer.FindBestHealPlay(
                            card,
                            Manager.Instance.enemy
                        );

                    if (heal == null)
                        return int.MinValue;

                    score += heal.score;
                    break;
                }

            case EffectType.Shield:
                {
                    AIAnalyzer.AIShieldOption shield =
                        aiAnalyzer.FindBestShieldPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (shield == null)
                        return int.MinValue;

                    score += shield.score;
                    break;
                }

            case EffectType.DamageArea:
                {
                    AIAnalyzer.AIAreaOption area =
                        aiAnalyzer.FindBestDamageAreaPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (area == null)
                        return int.MinValue;

                    score += area.score;
                    break;
                }

            case EffectType.Petrify:
                {
                    AIAnalyzer.AIPetrifyOption petrify =
                        aiAnalyzer.FindBestPetrifyPlay(
                            card,
                            Manager.Instance.enemy,
                            Manager.Instance.player
                        );

                    if (petrify == null)
                        return int.MinValue;

                    score += petrify.score;
                    break;
                }

            case EffectType.Terrain:
                {
                    AITerrainOption terrain = aiAnalyzer.FindBestTerrainPlay(
                        card,
                        Manager.Instance.enemy,
                        Manager.Instance.player
                    );

                    if (terrain == null)
                        return int.MinValue;

                    score += 20 + terrain.score;
                    break;
                }

            case EffectType.Trap:
                {
                    AIAnalyzer.AITrapOption trap = aiAnalyzer.FindBestTrapPlay(card, Manager.Instance.enemy, Manager.Instance.player);
                    if (trap == null) return int.MinValue;
                    score += trap.score;
                    break;
                }

            case EffectType.TeamHeal:
                {
                    AIAnalyzer.AITeamHealOption tHeal = aiAnalyzer.FindBestTeamHealPlay(card, Manager.Instance.enemy);
                    if (tHeal == null) return int.MinValue;
                    score += tHeal.score;
                    break;
                }

            case EffectType.Ascension:
                {
                    AIAnalyzer.AIUnitTargetOption asc = aiAnalyzer.FindBestAscensionPlay(card, Manager.Instance.enemy);
                    if (asc == null) return int.MinValue;
                    score += asc.score;
                    break;
                }

            case EffectType.AbsoluteBulwark:
                {
                    AIAnalyzer.AIUnitTargetOption bulwark = aiAnalyzer.FindBestBulwarkPlay(card, Manager.Instance.enemy, Manager.Instance.player);
                    if (bulwark == null) return int.MinValue;
                    score += bulwark.score;
                    break;
                }

            default:
                return int.MinValue;
        }

        Unit sourceUnit = GetSourceUnitForCard(card);
        int finalCost = sourceUnit != null ? sourceUnit.GetCardCost(card) : card.cost;
        if (finalCost > currentMana) score -= 1000;

        return score;
    }

    private IEnumerator MoveUnitsRoutine()
    {
        PlayerResources enemy = TurnManager.Instance.enemy;
        PlayerResources player = TurnManager.Instance.player;

        if (enemy == null || player == null || GridControler.Instance == null)
            yield break;

        List<GameObject> enemyUnitsSnapshot = new List<GameObject>(enemy.units);

        foreach (GameObject obj in enemyUnitsSnapshot)
        {
            if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
                yield break;

            if (obj == null)
                continue;

            Unit unit = obj.GetComponent<Unit>();

            if (unit == null || !unit.CanAct())
                continue;

            Unit closestEnemy = null;
            float closestDistance = float.MaxValue;

            // Buscar el enemigo más cercano.
            foreach (GameObject targetObj in player.units)
            {
                if (targetObj == null)
                    continue;

                Unit target = targetObj.GetComponent<Unit>();

                if (target == null)
                    continue;

                float distance = Vector2.Distance(
                    unit.currentCell,
                    target.currentCell
                );

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestEnemy = target;
                }
            }

            if (closestEnemy == null)
                continue;

            // Buscar una casilla libre que acerque a la unidad.
            TileClick bestTile = null;
            float bestDistance = closestDistance;

            for (int x = 0; x < GridControler.Instance.width; x++)
            {
                for (int y = 0; y < GridControler.Instance.height; y++)
                {
                    TileClick cell = GridControler.Instance.GetTile(new Vector2Int(x, y));

                    if (cell == null || !cell.IsFree())
                        continue;

                    int movement = EffectZone.GetMovementRange(unit, cell.cellCoords);

                    int distanceFromUnit =
                        Mathf.Abs(cell.cellCoords.x - unit.currentCell.x) +
                        Mathf.Abs(cell.cellCoords.y - unit.currentCell.y);

                    if (distanceFromUnit == 0 || distanceFromUnit > movement)
                        continue;

                    float distanceToEnemy = Vector2.Distance(
                        cell.cellCoords,
                        closestEnemy.currentCell
                    );

                    if (distanceToEnemy < bestDistance)
                    {
                        bestDistance = distanceToEnemy;
                        bestTile = cell;
                    }
                }
            }

            if (bestTile != null)
            {
                unit.MoveTo(bestTile.cellCoords);

                yield return new WaitForSeconds(0.3f);
            }
        }
    }

    private Unit GetSourceUnitForCard(CardSO card)
    {
        PlayerResources enemy = TurnManager.Instance.enemy;
        if (enemy == null) return null;

        foreach (GameObject obj in enemy.units)
        {
            if (obj == null) continue;

            Unit unit = obj.GetComponent<Unit>();

            if (unit == null || !unit.CanAct())
                continue;

            if (!unit.CanUseCardElement(card))
                continue;

            return unit;
        }

        return null;
    }
}
