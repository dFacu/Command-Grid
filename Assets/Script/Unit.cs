// Unit.cs
using System.Collections;
using UnityEngine;

public class Unit : MonoBehaviour
{
    public PlayerResources owner;

    public Element HasElement;
    public int maxHealth = 15;
    public int health;
    public int movementRange = 1;   // cuántas celdas puede moverse por turno

    public GameObject marker;

    public bool hasMovedThisTurn;

    public Vector2Int currentCell;

    public bool isPetrified = false;
    public int petrifiedTurns = 0;

    public int burnTurns = 0;
    public int burnDamagePerTurn = 1;
    public bool IsBurned => burnTurns > 0;

    public bool isCharged = false;
    public int nextAttackBonusDamage = 0;
    public bool nextAttackAppliesBurn = false;
    public int nextThunderBonusDamage = 0;
    public bool isAnchoredThisTurn = false;

    public int shield = 0;

    [Header("Pasivas de Kalyar")]
    public bool hasKalyarPassive;

    [Header("Pasivas de Heraldo")]
    public bool hasHeraldoPassive;
    // Control de activación por vuelta.
    public bool heraldoPassiveUsed;

    [Header("Pasivas del Orquestador")]
    public bool hasOrquestadorPassive;

    // Convergencia Arcana
    public bool convergenceUsed;

    // Resonancia Elemental
    public bool resonanceAvailable;
    public Element firstResonanceElement;

    [Header("Pasivas del Sabio")]
    public bool hasSagePassive;

    [Header("Estados de Cartas (Ascenso / Baluarte)")]
    public bool hasAscension;
    public int ascensionBonusPerTurn;
    public int ascensionTurnsElapsed;
    public int ascensionMaxTurns;
    public bool isBulwarkProtected;
    public int bulwarkTurnsRemaining;

    private bool deathHandled;
    private bool isMoving;
    private SpriteRenderer mainSpriteRenderer;
    private Color originalSpriteColor = Color.white;
    private Vector3 originalSpriteLocalPos;
    private Vector3 originalSpriteLocalScale = Vector3.one;
    private Coroutine moveCoroutine;
    private Coroutine flashCoroutine;
    private Coroutine lungeCoroutine;

    private void Awake()
    {
        health = maxHealth;
        CacheMainSprite();

        if (GetComponent<SpriteBillboard>() == null)
            gameObject.AddComponent<SpriteBillboard>();

        // Desactivar únicamente la barra de vida flotante (UnitWorldBar), manteniendo activo el Canvas del marcador de selección.
        UnitWorldHUD worldHud = GetComponent<UnitWorldHUD>();
        if (worldHud != null)
            worldHud.enabled = false;

        Transform worldBar = transform.Find("UnitWorldBar");
        if (worldBar != null)
            worldBar.gameObject.SetActive(false);

        if (marker != null)
        {
            if (marker.transform.parent != null)
                marker.transform.parent.gameObject.SetActive(true);
            marker.SetActive(false);
        }

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }
    }

    private void CacheMainSprite()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in renderers)
        {
            // Mantener intacta la sombra del suelo (sortingOrder negativo)
            if (sr != null && sr.sortingOrder >= 0)
            {
                mainSpriteRenderer = sr;
                originalSpriteColor = sr.color;
                originalSpriteLocalPos = sr.transform.localPosition;
                originalSpriteLocalScale = sr.transform.localScale;
                break;
            }
        }
    }

    public void Initialize(PlayerResources ownerRef)
    {
        owner = ownerRef;
    }

    public void ResetTurnPassives()
    {
        heraldoPassiveUsed = false;
        convergenceUsed = false;
        resonanceAvailable = false;
        firstResonanceElement = Element.None;
        nextAttackBonusDamage = 0;
        nextAttackAppliesBurn = false;
        nextThunderBonusDamage = 0;
        isAnchoredThisTurn = false;
    }

    /// <summary>Calcula el rango de movimiento efectivo hacia una casilla sumando zonas y aura del Comandante.</summary>
    public int GetAvailableMovementForCell(Vector2Int destinationCell)
    {
        int availableMovement = EffectZone.GetMovementRange(this, destinationCell);
        if (owner != null)
            availableMovement += owner.GetCommanderExtraMoves();

        return Mathf.Max(0, availableMovement);
    }

    /// <summary>Indica si la unidad puede moverse legalmente a la casilla indicada en este momento.</summary>
    public bool CanMoveToCell(TileClick destinationTile)
    {
        if (destinationTile == null || !destinationTile.IsFree() || !CanAct() || hasMovedThisTurn || isMoving || deathHandled)
            return false;

        int distance = GridControler.GetGridDistance(currentCell, destinationTile.cellCoords);
        return distance > 0 && distance <= GetAvailableMovementForCell(destinationTile.cellCoords);
    }

    public void MoveTo(Vector2Int cell)
    {
        if (isPetrified || isBulwarkProtected || hasMovedThisTurn || isMoving || deathHandled)
            return;

        if (GridControler.Instance != null)
        {
            TileClick destinationTile = GridControler.Instance.GetTile(cell);
            if (destinationTile == null || !destinationTile.IsFree())
            {
                Debug.Log("Casilla inválida u ocupada.");
                if (owner != null && owner.ownerType == Owner.Player)
                    CombatToastUI.Show("Casilla inválida u ocupada.");
                return;
            }
        }

        int distance = GridControler.GetGridDistance(currentCell, cell);
        int availableMovement = GetAvailableMovementForCell(cell);

        if (distance <= 0 || distance > availableMovement)
        {
            Debug.Log("No podés moverte tan lejos.");
            if (owner != null && owner.ownerType == Owner.Player)
                CombatToastUI.Show("La casilla está fuera de rango de movimiento.");
            return;
        }

        Vector2Int previousCell = currentCell;
        Vector3 startPos = transform.position;
        Vector3 targetPos = new Vector3(cell.x, 0.5f, cell.y);

        currentCell = cell;
        hasMovedThisTurn = true;
        BattleLogUI.Log($"{CleanUnitName()} se movió a ({cell.x}, {cell.y}).", GetLogCategory());
        AudioManager.Play(AudioManager.SfxType.Move);

        if (GridControler.Instance != null)
            GridControler.Instance.MoveUnitOnGrid(this, previousCell, cell);

        GridCellHighlighter.RefreshBoardVisuals();

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        if (gameObject.activeInHierarchy)
        {
            moveCoroutine = StartCoroutine(SmoothWalkRoutine(startPos, targetPos, cell));
        }
        else
        {
            transform.position = targetPos;
            CompleteArrivalAtCell(cell);
        }
    }

    private IEnumerator SmoothWalkRoutine(Vector3 startPos, Vector3 targetPos, Vector2Int cell, float duration = 0.18f)
    {
        isMoving = true;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = t * t * (3f - 2f * t);
            transform.position = Vector3.Lerp(startPos, targetPos, eased);
            yield return null;
        }

        transform.position = targetPos;
        isMoving = false;
        moveCoroutine = null;

        if (!deathHandled)
            CompleteArrivalAtCell(cell);
    }

    private void CompleteArrivalAtCell(Vector2Int cell)
    {
        if (GridControler.Instance != null)
        {
            TileClick enteredTile = GridControler.Instance.GetTile(cell);
            if (enteredTile != null && enteredTile.hasTrap)
            {
                enteredTile.TriggerTrap(this);
                if (deathHandled) return;
            }
        }

        EffectZone.CheckFireMovement(this, cell);
        if (deathHandled) return;

        CheckHeraldoReaction();
    }

    public void TakeDamage(int dmg)
    {
        if (dmg <= 0 || deathHandled)
            return;

        int remainingDamage = dmg;
        int absorbed = 0;

        if (shield > 0)
        {
            absorbed = Mathf.Min(shield, remainingDamage);
            shield -= absorbed;
            remainingDamage -= absorbed;
        }

        health -= remainingDamage;
        BattleLogUI.Log($"{CleanUnitName()} recibió {dmg} de daño ({Mathf.Max(0, health)}/{maxHealth}).", GetLogCategory());
        AudioManager.Play(AudioManager.SfxType.Hit);

        TriggerSpriteFeedback(new Color(1f, 0.34f, 0.34f, 1f), shake: true);

        if (absorbed > 0 && remainingDamage == 0)
            FloatingCombatTextUI.Spawn(transform.position, $"Escudo -{absorbed}", new Color(0.45f, 0.88f, 1f, 1f));
        else
            FloatingCombatTextUI.Spawn(transform.position, $"-{dmg}", new Color(1f, 0.38f, 0.38f, 1f));

        if (health <= 0)
        {
            health = 0;
            HandleDeath();
        }
    }

    public void PlayAttackLunge(Vector3 targetWorldPos)
    {
        if (deathHandled || mainSpriteRenderer == null || !gameObject.activeInHierarchy)
            return;

        if (lungeCoroutine != null)
            StopCoroutine(lungeCoroutine);

        lungeCoroutine = StartCoroutine(LungeRoutine(targetWorldPos));
    }

    private IEnumerator LungeRoutine(Vector3 targetWorldPos)
    {
        Vector3 dir = targetWorldPos - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f)
            dir = transform.right;
        dir.Normalize();

        Vector3 peakPos = originalSpriteLocalPos + mainSpriteRenderer.transform.parent.InverseTransformDirection(dir) * 0.28f;
        float outTime = 0.07f;
        float elapsed = 0f;

        while (elapsed < outTime)
        {
            elapsed += Time.deltaTime;
            mainSpriteRenderer.transform.localPosition = Vector3.Lerp(originalSpriteLocalPos, peakPos, Mathf.Clamp01(elapsed / outTime));
            yield return null;
        }

        float backTime = 0.11f;
        elapsed = 0f;
        while (elapsed < backTime)
        {
            elapsed += Time.deltaTime;
            mainSpriteRenderer.transform.localPosition = Vector3.Lerp(peakPos, originalSpriteLocalPos, Mathf.Clamp01(elapsed / backTime));
            yield return null;
        }

        mainSpriteRenderer.transform.localPosition = originalSpriteLocalPos;
        lungeCoroutine = null;
    }

    private void TriggerSpriteFeedback(Color flashColor, bool shake)
    {
        if (mainSpriteRenderer == null || !gameObject.activeInHierarchy)
            return;

        if (flashCoroutine != null)
            StopCoroutine(flashCoroutine);

        flashCoroutine = StartCoroutine(FlashAndShakeRoutine(flashColor, shake));
    }

    private IEnumerator FlashAndShakeRoutine(Color flashColor, bool shake)
    {
        mainSpriteRenderer.color = flashColor;
        float duration = 0.18f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            mainSpriteRenderer.color = Color.Lerp(flashColor, originalSpriteColor, t);

            if (shake && lungeCoroutine == null)
            {
                float offset = Mathf.Sin(t * Mathf.PI * 5f) * 0.08f * (1f - t);
                mainSpriteRenderer.transform.localPosition = originalSpriteLocalPos + new Vector3(offset, 0f, 0f);
            }

            yield return null;
        }

        mainSpriteRenderer.color = originalSpriteColor;
        if (shake && lungeCoroutine == null)
            mainSpriteRenderer.transform.localPosition = originalSpriteLocalPos;

        flashCoroutine = null;
    }

    private void HandleDeath()
    {
        if (deathHandled)
            return;

        deathHandled = true;
        AudioManager.Play(AudioManager.SfxType.Death);

        Debug.Log($"{gameObject.name} ha sido derrotado");
        BattleLogUI.Log($"{CleanUnitName()} fue derrotado.", BattleLogUI.LogCategory.System);

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (GridControler.Instance != null)
        {
            GridControler.Instance.ClearCellIfUnit(currentCell, gameObject);
        }

        if (owner != null)
        {
            owner.UnregisterUnit(gameObject);
        }

        if (this is Commander && TurnManager.Instance != null)
        {
            TurnManager.Instance.NotifyCommanderDefeated(owner);
        }

        if (gameObject.activeInHierarchy && mainSpriteRenderer != null)
            StartCoroutine(DeathFadeRoutine());
        else
            Destroy(gameObject);
    }

    private IEnumerator DeathFadeRoutine()
    {
        float duration = 0.25f;
        float elapsed = 0f;
        Color startCol = mainSpriteRenderer.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            if (mainSpriteRenderer != null)
            {
                mainSpriteRenderer.color = new Color(startCol.r, startCol.g, startCol.b, 1f - t);
                mainSpriteRenderer.transform.localScale = Vector3.Lerp(originalSpriteLocalScale, originalSpriteLocalScale * 0.72f, t);
            }
            yield return null;
        }

        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (!deathHandled && GridControler.Instance != null)
        {
            GridControler.Instance.ClearCellIfUnit(currentCell, gameObject);
        }
    }

    public bool IsInAttackRange(Unit target)
    {
        if (target == null)
            return false;

        // currentCell y target.currentCell deberían ser Vector2Int
        int dist = Mathf.Abs(this.currentCell.x - target.currentCell.x) +
                   Mathf.Abs(this.currentCell.y - target.currentCell.y);

        // Usamos distancia Manhattan (más común en grids)
        return dist <= 1;
    }

    public void SetSelected(bool isSelected)
    {
        if (marker != null)
        {
            if (isSelected && marker.transform.parent != null && !marker.transform.parent.gameObject.activeSelf)
                marker.transform.parent.gameObject.SetActive(true);
            marker.SetActive(isSelected);
        }
    }

    /// <summary>Limpia quemaduras, petrificación y carga eléctrica sobre esta unidad.</summary>
    public void CleanseNegativeStates()
    {
        bool hadAny = isPetrified || burnTurns > 0 || isCharged;
        isPetrified = false;
        petrifiedTurns = 0;
        burnTurns = 0;
        burnDamagePerTurn = 1;
        isCharged = false;

        if (hadAny)
            BattleLogUI.Log($"{CleanUnitName()} limpió sus estados negativos.", BattleLogUI.LogCategory.System);
    }

    public void Petrify(int turns)
    {
        isPetrified = true;
        petrifiedTurns = Mathf.Max(petrifiedTurns, turns);

        Debug.Log($"{name} fue convertido en piedra por {petrifiedTurns} turnos.");
        BattleLogUI.Log($"{CleanUnitName()} quedó petrificado ({petrifiedTurns} t).", BattleLogUI.LogCategory.System);
    }

    public void ApplyBurn(int turns, int damagePerTurn = 1)
    {
        if (IsImmuneToCardEffects() || turns <= 0)
            return;

        burnTurns = Mathf.Max(burnTurns, turns);
        burnDamagePerTurn = Mathf.Max(burnDamagePerTurn, damagePerTurn);
        BattleLogUI.Log($"{CleanUnitName()} sufrió Quemadura ({burnTurns} t).", BattleLogUI.LogCategory.System);
    }

    public int ConsumeBurn()
    {
        int remaining = burnTurns;
        burnTurns = 0;
        burnDamagePerTurn = 1;
        return remaining;
    }

    public void ApplyCharged()
    {
        if (IsImmuneToCardEffects())
            return;

        isCharged = true;
        BattleLogUI.Log($"{CleanUnitName()} quedó Cargado.", BattleLogUI.LogCategory.System);
    }

    public bool ConsumeCharged()
    {
        if (!isCharged)
            return false;

        isCharged = false;
        return true;
    }

    public void ProcessBurnTurn()
    {
        if (burnTurns <= 0)
            return;

        TakeDamage(burnDamagePerTurn);
        BattleLogUI.Log($"{CleanUnitName()} recibió {burnDamagePerTurn} de daño por Quemadura.", BattleLogUI.LogCategory.System);
        burnTurns--;
        if (burnTurns <= 0)
        {
            burnTurns = 0;
            burnDamagePerTurn = 1;
        }
    }

    public void ReducePetrification()
    {
        if (!isPetrified)
            return;

        petrifiedTurns--;

        if (petrifiedTurns <= 0)
        {
            petrifiedTurns = 0;
            isPetrified = false;

            Debug.Log($"{name} ya no está petrificado.");
        }
    }

    public bool IsImmuneToCardEffects()
    {
        return isBulwarkProtected;
    }

    public bool CanAct()
    {
        return !isPetrified && !isBulwarkProtected;
    }

    public void ApplyBulwark(int turns)
    {
        isBulwarkProtected = true;
        bulwarkTurnsRemaining = Mathf.Max(bulwarkTurnsRemaining, Mathf.Max(1, turns));
        BattleLogUI.Log($"{CleanUnitName()} recibió Baluarte Absoluto ({bulwarkTurnsRemaining} rondas).", GetLogCategory());
    }

    public void ReduceBulwark()
    {
        if (!isBulwarkProtected)
            return;

        bulwarkTurnsRemaining--;
        if (bulwarkTurnsRemaining <= 0)
        {
            bulwarkTurnsRemaining = 0;
            isBulwarkProtected = false;
            BattleLogUI.Log($"Baluarte Absoluto terminó en {CleanUnitName()}.", GetLogCategory());
        }
    }

    public void ApplyAscension(int bonusPerTurn, int maxTurns)
    {
        hasAscension = true;
        ascensionBonusPerTurn = Mathf.Max(1, bonusPerTurn);
        ascensionTurnsElapsed = 0;
        ascensionMaxTurns = Mathf.Max(1, maxTurns);
        BattleLogUI.Log($"{CleanUnitName()} activó Ascenso de las Cenizas ({ascensionMaxTurns}t).", GetLogCategory());
    }

    public int GetAscensionDamageBonus()
    {
        return hasAscension ? ascensionTurnsElapsed * ascensionBonusPerTurn : 0;
    }

    public void AdvanceAscensionTurn()
    {
        if (!hasAscension || deathHandled)
            return;

        ascensionTurnsElapsed++;

        if (ascensionTurnsElapsed >= ascensionMaxTurns)
        {
            hasAscension = false;
            Debug.Log($"Ascenso de las Cenizas cumplió {ascensionMaxTurns} turnos. {name} muere automáticamente.");
            BattleLogUI.Log($"Ascenso consumió a {CleanUnitName()} al completar {ascensionMaxTurns} turnos.", GetLogCategory());
            ForceKill();
            return;
        }

        BattleLogUI.Log($"Ascenso ({ascensionTurnsElapsed}/{ascensionMaxTurns}) en {CleanUnitName()}: +{GetAscensionDamageBonus()} daño.", GetLogCategory());
    }

    public void ForceKill()
    {
        HandleDeath();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || deathHandled)
            return;

        int before = health;
        health = Mathf.Min(health + amount, maxHealth);
        int gained = Mathf.Max(0, health - before);

        Debug.Log($"{name} ahora tiene {health}/{maxHealth} de vida.");
        BattleLogUI.Log($"{CleanUnitName()} recuperó {amount} de vida.", GetLogCategory());
        AudioManager.Play(AudioManager.SfxType.Heal);
        TriggerSpriteFeedback(new Color(0.55f, 1f, 0.65f, 1f), shake: false);
        FloatingCombatTextUI.Spawn(transform.position, $"+{gained} HP", new Color(0.36f, 0.96f, 0.56f, 1f));
    }

    public void AddShield(int amount)
    {
        if (amount <= 0 || deathHandled)
            return;

        shield += amount;

        Debug.Log($"{name} recibió {amount} de escudo. Escudo actual: {shield}");
        BattleLogUI.Log($"{CleanUnitName()} ganó +{amount} escudo.", GetLogCategory());
        AudioManager.Play(AudioManager.SfxType.Shield);
        TriggerSpriteFeedback(new Color(0.65f, 0.92f, 1f, 1f), shake: false);
        FloatingCombatTextUI.Spawn(transform.position, $"+{amount} Escudo", new Color(0.45f, 0.88f, 1f, 1f));
    }

    public IEnumerator ForcedMoveTo(
        Vector2Int cell,
        float duration = 0.2f)
    {
        Vector3 startPosition = transform.position;

        Vector3 targetPosition = new Vector3(
            cell.x,
            0.5f,
            cell.y
        );

        Vector2Int previousCell = currentCell;
        currentCell = cell;

        if (GridControler.Instance != null)
        {
            GridControler.Instance.MoveUnitOnGrid(this, previousCell, cell);
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            // Pequeño impulso vertical durante el empuje.
            float height = Mathf.Sin(t * Mathf.PI) * 0.35f;

            transform.position =
                Vector3.Lerp(startPosition, targetPosition, t)
                + Vector3.up * height;

            yield return null;
        }

        transform.position = targetPosition;

        if (GridControler.Instance != null)
        {
            TileClick enteredTile = GridControler.Instance.GetTile(cell);
            if (enteredTile != null && enteredTile.hasTrap)
            {
                enteredTile.TriggerTrap(this);
                if (deathHandled) yield break;
            }
        }

        EffectZone.CheckFireMovement(this, cell);
        if (deathHandled) yield break;

        CheckHeraldoReaction();
    }

    public void CheckHeraldoReaction()
    {
        if (owner == null || deathHandled)
            return;

        // Buscar todas las unidades activas.
        Unit[] allUnits = FindObjectsByType<Unit>();

        foreach (Unit heraldo in allUnits)
        {
            if (heraldo == null || heraldo == this)
                continue;

            if (!heraldo.hasHeraldoPassive)
                continue;

            if (heraldo.owner == null || heraldo.owner == owner)
                continue;

            if (heraldo.heraldoPassiveUsed)
                continue;

            // Distancia entre las casillas.
            int distance =
                Mathf.Abs(currentCell.x - heraldo.currentCell.x) +
                Mathf.Abs(currentCell.y - heraldo.currentCell.y);

            // Adyacencia ortogonal.
            if (distance == 1)
            {
                heraldo.heraldoPassiveUsed = true;

                TakeDamage(1);

                Debug.Log(
                    $"¡Llama Reactiva! {heraldo.name} infligió " +
                    $"1 punto de daño a {name}."
                );

                if (deathHandled)
                    return;
            }
        }
    }

    public int GetCardCost(CardSO card)
    {
        if (card == null)
            return 0;

        int finalCost = card.cost;

        // Pasiva del Orquestador (solo aplica a cartas con elemento específico).
        if (hasOrquestadorPassive &&
            card.elements != Element.All &&
            card.elements != Element.None &&
            resonanceAvailable &&
            card.elements != firstResonanceElement)
        {
            finalCost = Mathf.Max(0, finalCost - 1);
        }

        // Descuento del Nexus.
        finalCost -= EffectZone.GetNexusDiscount(this, card);

        return Mathf.Max(0, finalCost);
    }

    public bool CanUseCardElement(CardSO card)
    {
        if (card == null)
            return false;

        // Las cartas neutrales (None) pueden ser utilizadas por cualquier unidad.
        if (card.elements == Element.None)
            return true;

        // Las unidades All (Comandantes, Orquestador) pueden usar cualquier carta.
        if (HasElement == Element.All)
            return true;

        return HasElement == card.elements;
    }

    private string CleanUnitName()
    {
        return gameObject.name.Replace("(Clone)", string.Empty).Trim();
    }

    private BattleLogUI.LogCategory GetLogCategory()
    {
        return owner != null && owner.ownerType == Owner.AI
            ? BattleLogUI.LogCategory.Enemy
            : BattleLogUI.LogCategory.Player;
    }

    public void RegisterElementalCard(CardSO card)
    {
        if (!hasOrquestadorPassive || card == null)
            return;

        // Las cartas neutrales (None) y All no participan de las pasivas elementales.
        if (card.elements == Element.All || card.elements == Element.None)
            return;

        // Primera carta elemental de esta vuelta.
        if (!convergenceUsed)
        {
            convergenceUsed = true;
            firstResonanceElement = card.elements;
            resonanceAvailable = true;

            if (owner != null)
            {
                owner.currentPoints = Mathf.Min(
                    owner.currentPoints + 1,
                    owner.maxPoints
                );
            }

            Debug.Log(
                $"{name}: ¡Convergencia Arcana! " +
                "El jugador obtiene 1 punto de maná."
            );

            return;
        }

        // Una carta de elemento diferente consume la resonancia.
        if (resonanceAvailable &&
            card.elements != firstResonanceElement)
        {
            resonanceAvailable = false;

            Debug.Log(
                $"{name}: ¡Resonancia Elemental consumida!"
            );
        }
    }
}