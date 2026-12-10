using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PushResult
{
    public bool moved;
}

public class CardExecutor : MonoBehaviour
{
    public static CardExecutor Instance;

    private void Awake()
    {
        Instance = this;
    }

    private void NotifyInvalidAction(PlayerResources owner, string message)
    {
        Debug.Log(message);

        if (owner != null && owner.ownerType == Owner.Player)
            CombatToastUI.Show(message);
    }

    public bool PlayExecuter(CardSO card, TileClick tile, Unit target, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (card == null)
            return false;

        switch (card.effectType)
        {
            case EffectType.SpawnUnit:
                return SpawnUnit(card, tile, owner);
            case EffectType.Petrify:
                return PetrifyEnemies(card, owner, targetOwner);
            case EffectType.Damage:
                return DamageEnemy(card, target, owner, sourceUnit);
            case EffectType.Heal:
                return HealUnit(card, target, owner, sourceUnit);
            case EffectType.Trap:
                return PlaceTrap(card, tile, owner, sourceUnit);
            case EffectType.Terrain:
                return PlaceZone(card, tile, owner, sourceUnit);
            case EffectType.DamageArea:
                return DamageArea(card, tile, owner, targetOwner, sourceUnit);
            case EffectType.Shield:
                return AddShield(card, target, owner, sourceUnit);
            case EffectType.Knockback:
                return ApplyKnockback(card, tile, owner, targetOwner, sourceUnit);
            case EffectType.Teleport:
                return TeleportUnit(card, tile, target, owner, sourceUnit);
            case EffectType.Ascension:
                return ApplyAscension(card, target, owner, sourceUnit);
            case EffectType.TeamHeal:
                return ApplyTeamHeal(card, owner, sourceUnit);
            case EffectType.AbsoluteBulwark:
                return ApplyAbsoluteBulwark(card, target, owner, sourceUnit);
        }

        return false;
    }

    private bool ValidateSourceCanCast(CardSO card, PlayerResources owner, Unit sourceUnit)
    {
        if (sourceUnit == null)
        {
            NotifyInvalidAction(owner, "Debés seleccionar una unidad para usar esta carta.");
            return false;
        }

        if (sourceUnit.isPetrified)
        {
            NotifyInvalidAction(owner, "Una unidad petrificada no puede usar cartas.");
            return false;
        }

        if (sourceUnit.isBulwarkProtected)
        {
            NotifyInvalidAction(owner, "Una unidad bajo Baluarte Absoluto no puede usar cartas.");
            return false;
        }

        if (!sourceUnit.CanUseCardElement(card))
        {
            NotifyInvalidAction(owner, $"Esta unidad no domina el elemento requerido ({card.elements}).");
            return false;
        }

        return true;
    }

    private bool SpawnUnit(CardSO card, TileClick tile, PlayerResources owner)
    {
        if (tile == null || card.prefab == null || owner == null)
            return false;

        if (GridControler.Instance == null)
            return false;

        if (!GridControler.Instance.CanSpawnUnitAt(tile.cellCoords, owner))
        {
            NotifyInvalidAction(owner, "Solo podés invocar unidades en tu zona base o alrededor de tu Comandante.");
            return false;
        }

        bool creada = GridControler.Instance.AddObjectToGrid(card.prefab, tile.cellCoords, owner);

        if (!creada)
        {
            NotifyInvalidAction(owner, "No se pudo invocar la unidad en esa casilla.");
            return false;
        }

        PlayCardEffect(card, tile.transform.position);

        Debug.Log($"Unidad invocada en {tile.cellCoords}");

        return true;
    }

    private bool PetrifyEnemies(CardSO card, PlayerResources owner, PlayerResources targets)
    {
        if (card == null || owner == null || targets == null)
            return false;

        List<Unit> units = new List<Unit>();
        foreach (GameObject unitObj in targets.units)
        {
            if (unitObj == null) continue;
            Unit u = unitObj.GetComponent<Unit>();
            if (u != null) units.Add(u);
        }

        bool affectedAny = false;

        foreach (Unit unit in units)
        {
            if (unit == null || unit.owner == null)
                continue;

            // Afectar únicamente a las unidades rivales sin protección absoluta.
            if (unit.owner.ownerType == owner.ownerType || unit.IsImmuneToCardEffects())
                continue;

            unit.Petrify(card.value);
            affectedAny = true;
        }

        if (affectedAny)
        {
            Vector3 effectPos = new Vector3(4, 1, 2);
            PlayCardEffect(card, effectPos);

            Debug.Log(
                $"{card.name}: los enemigos fueron petrificados " +
                $"por {card.value} turnos."
            );
        }

        return affectedAny;
    }

    private bool DamageEnemy(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || target == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        // No permitir atacar unidades aliadas.
        if (target.owner == null)
            return false;

        if (target.owner.ownerType == owner.ownerType)
        {
            NotifyInvalidAction(owner, "No podés atacar una unidad aliada.");
            return false;
        }

        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "El objetivo está protegido por Baluarte Absoluto.");
            return false;
        }

        // Calcular la distancia en grilla desde quien lanza la carta hasta el objetivo.
        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            target.currentCell
        );

        if (distance > card.distance)
        {
            NotifyInvalidAction(
                owner,
                $"Objetivo fuera de alcance ({distance:F0}/{card.distance})."
            );
            return false;
        }

        // Calcular bonus de ataque de las zonas activas.
        int damageTotal = CalculateDamage(card, sourceUnit);

        Vector3 effectPos = new Vector3(
            target.transform.position.x,
            target.transform.position.y,
            target.transform.position.z - 0.2f
        );

        // Aplicar daño.
        target.TakeDamage(damageTotal);

        PlayCardEffect(card, effectPos);

        Debug.Log(
            $"Daño base: {card.value} | " +
            $"Daño total: {damageTotal}"
        );

        return true;
    }

    private bool HealUnit(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || target == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        // La curación solo puede afectar unidades aliadas.
        if (target.owner == null ||
            target.owner.ownerType != owner.ownerType)
        {
            NotifyInvalidAction(owner, "Solo podés curar unidades aliadas.");
            return false;
        }

        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "La unidad está protegida por Baluarte Absoluto.");
            return false;
        }

        // Validar el alcance desde la unidad que lanza la carta.
        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            target.currentCell
        );

        if (distance > card.distance)
        {
            NotifyInvalidAction(
                owner,
                $"Objetivo fuera de alcance ({distance:F0}/{card.distance})."
            );
            return false;
        }

        // Calcular la curación.
        int healingAmount = card.value;

        // Pasiva de Kalyar: Corriente Vital.
        if (sourceUnit.hasKalyarPassive &&
            EffectZone.IsUnitInsideWaterZone(sourceUnit))
        {
            healingAmount += 1;

            Debug.Log("¡Corriente Vital! Kalyar potencia la curación +1.");
        }

        // Aplicar curación.
        target.Heal(healingAmount);

        Vector3 newVector3 = new Vector3(
            target.transform.position.x,
            target.transform.position.y - 0.2f,
            target.transform.position.z
        );

        PlayCardEffect(card, newVector3);

        Debug.Log(
            $"{sourceUnit.name} usó {card.cardName} para curar a " +
            $"{target.name} por {healingAmount} puntos."
        );

        return true;
    }

    private bool PlaceTrap(CardSO card, TileClick tile, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || tile == null || owner == null)
            return false;

        if (tile.hasTrap)
        {
            NotifyInvalidAction(owner, "Esta casilla ya tiene una trampa.");
            return false;
        }

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        // Interacción con Bastión Ancestral: alcance global desde dentro del Bastión.
        bool globalRange = EffectZone.IsUnitInsideEarthBastion(sourceUnit);

        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            tile.cellCoords
        );

        if (!globalRange && distance > card.distance)
        {
            NotifyInvalidAction(owner, "La casilla está fuera del alcance de la carta.");
            return false;
        }

        // Colocar la trampa con propietario (solo se activa con unidades enemigas).
        tile.hasTrap = true;
        tile.trapDamage = Mathf.Max(1, card.value);
        tile.trapOwner = owner;

        Renderer cellRenderer = tile.GetComponent<Renderer>();
        if (cellRenderer != null)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            cellRenderer.GetPropertyBlock(block);
            Color trapColor = new Color(0.2f, 0.8f, 1f, 0.35f);
            block.SetColor("_Color", trapColor);
            block.SetColor("_BaseColor", trapColor);
            cellRenderer.SetPropertyBlock(block);
        }

        PlayCardEffect(card, tile.transform.position);

        Debug.Log(
            $"Trampa colocada en {tile.name}. Daño: {tile.trapDamage}"
        );

        return true;
    }

    private bool PlaceZone(CardSO card, TileClick tile, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || tile == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            tile.cellCoords
        );

        if (distance > card.distance)
        {
            NotifyInvalidAction(owner, "La casilla está fuera del alcance.");
            return false;
        }

        if (card.prefab == null)
        {
            Debug.LogError(
                $"La carta {card.cardName} no tiene un prefab asignado."
            );
            return false;
        }

        Vector3 spawnPosition = tile.transform.position;

        GameObject zoneObject = Instantiate(
            card.prefab,
            spawnPosition,
            Quaternion.identity
        );

        PlayCardEffect(card, tile.transform.position);

        EffectZone zone = zoneObject.GetComponent<EffectZone>();

        if (zone == null)
        {
            Debug.LogError(
                "El prefab de la zona no tiene el componente EffectZone."
            );

            Destroy(zoneObject);
            return false;
        }

        zone.Initialize(card, tile, owner);

        Debug.Log($"Se colocó la zona {card.cardName} en {tile.name}.");

        return true;
    }

    private bool DamageArea(CardSO card, TileClick tile, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (card == null || tile == null ||
            owner == null || targetOwner == null)
        {
            return false;
        }

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        // Validar alcance desde el lanzador hasta el centro del área.
        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            tile.cellCoords
        );

        if (distance > card.distance)
        {
            NotifyInvalidAction(owner, "El área seleccionada está fuera del alcance.");
            return false;
        }

        Vector2Int center = tile.cellCoords;

        int affectedUnits = 0;
        int damageTotal = CalculateDamage(card, sourceUnit);

        List<GameObject> enemySnapshot = new List<GameObject>(targetOwner.units);

        foreach (GameObject obj in enemySnapshot)
        {
            if (obj == null)
                continue;

            Unit enemy = obj.GetComponent<Unit>();

            if (enemy == null || enemy.IsImmuneToCardEffects())
                continue;

            if (!GridControler.IsWithinArea(center, enemy.currentCell, card.areaShape, card.areaSize))
                continue;

            enemy.TakeDamage(damageTotal);
            affectedUnits++;

            Debug.Log(
                $"{enemy.name} recibió {damageTotal} de daño."
            );
        }

        if (affectedUnits == 0)
        {
            NotifyInvalidAction(owner, "No hay enemigos dentro del área.");
            return false;
        }

        PlayCardEffect(card, tile.transform.position);

        Debug.Log(
            $"{card.cardName}: afectó a {affectedUnits} enemigos."
        );

        return true;
    }

    private bool AddShield(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        if (target == null)
            return false;

        // Solo permitir escudar unidades aliadas.
        if (target.owner == null ||
            target.owner.ownerType != owner.ownerType)
        {
            NotifyInvalidAction(owner, "Solo podés escudar unidades aliadas.");
            return false;
        }

        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "La unidad está protegida por Baluarte Absoluto.");
            return false;
        }

        // Validar alcance.
        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            target.currentCell
        );

        if (distance > card.distance)
        {
            NotifyInvalidAction(owner, "La unidad está fuera de alcance.");
            return false;
        }

        target.AddShield(card.value);

        PlayCardEffect(card, target.transform.position);

        return true;
    }

    private void PlayCardEffect(CardSO card, Vector3 position)
    {
        if (card == null || card.particlePrefab == null)
            return;

        GameObject effect = Instantiate(
            card.particlePrefab,
            position,
            Quaternion.identity
        );

        Destroy(effect, 5f);
    }

    private int CalculateDamage(CardSO card, Unit sourceUnit)
    {
        int bonus = EffectZone.GetTotalAttackBonus(sourceUnit);

        // Pasiva del Heraldo: Afinidad Ígnea.
        if (sourceUnit != null &&
            sourceUnit.hasHeraldoPassive &&
            card.elements == Element.Fire)
        {
            bonus += 1;

            Debug.Log("¡Afinidad Ígnea! El Heraldo aumenta su daño en +1.");
        }

        if (sourceUnit != null)
            bonus += sourceUnit.GetAscensionDamageBonus();

        return card.value + bonus;
    }

    private bool ApplyKnockback(CardSO card, TileClick tile, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (card == null || tile == null ||
            owner == null || targetOwner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        float distance = Vector2.Distance(
            sourceUnit.currentCell,
            tile.cellCoords
        );

        if (distance > card.distance)
        {
            NotifyInvalidAction(owner, "La casilla está fuera de alcance.");
            return false;
        }

        Vector2Int center = tile.cellCoords;

        List<Unit> allUnits = new List<Unit>();

        foreach (GameObject obj in owner.units.Concat(targetOwner.units))
        {
            if (obj == null) continue;

            Unit unit = obj.GetComponent<Unit>();

            if (unit != null && !allUnits.Contains(unit))
                allUnits.Add(unit);
        }

        // Seleccionamos los personajes dentro del área.
        List<Unit> affectedUnits = new List<Unit>();

        foreach (Unit unit in allUnits)
        {
            int dx = Mathf.Abs(unit.currentCell.x - center.x);
            int dy = Mathf.Abs(unit.currentCell.y - center.y);

            int distanceFromCenter = dx + dy;

            if (distanceFromCenter <= card.areaSize &&
                distanceFromCenter > 0 &&
                !unit.IsImmuneToCardEffects())
            {
                affectedUnits.Add(unit);
            }
        }

        if (affectedUnits.Count == 0)
        {
            NotifyInvalidAction(owner, "No hay unidades en el área de impacto.");
            return false;
        }

        // Reproducir el efecto en el centro de la explosión.
        PlayCardEffect(card, tile.transform.position);

        // Ejecutar el empuje de manera animada.
        StartCoroutine(
            KnockbackRoutine(card, affectedUnits, allUnits, center)
        );

        return true;
    }

    private IEnumerator KnockbackRoutine(CardSO card, List<Unit> affectedUnits, List<Unit> allUnits, Vector2Int center)
    {
        // Primero empujamos a los personajes más cercanos al centro.
        affectedUnits = affectedUnits
            .OrderBy(unit =>
                Mathf.Abs(unit.currentCell.x - center.x) +
                Mathf.Abs(unit.currentCell.y - center.y))
            .ToList();

        foreach (Unit unit in affectedUnits)
        {
            if (unit == null)
                continue;

            int dx = unit.currentCell.x - center.x;
            int dy = unit.currentCell.y - center.y;

            int distanceFromCenter = Mathf.Abs(dx) + Mathf.Abs(dy);

            int push = Mathf.Max(
                1,
                card.value - distanceFromCenter + 1
            );

            Vector2Int direction;

            if (Mathf.Abs(dx) >= Mathf.Abs(dy))
            {
                direction = new Vector2Int(
                    dx == 0 ? 0 : (int)Mathf.Sign(dx),
                    0
                );
            }
            else
            {
                direction = new Vector2Int(
                    0,
                    dy == 0 ? 0 : (int)Mathf.Sign(dy)
                );
            }

            // Cada unidad tiene su propio límite de empuje.
            for (int i = 0; i < push; i++)
            {
                if (unit == null)
                    break;

                PushResult result = new PushResult();

                yield return StartCoroutine(
                    TryPushUnit(
                        unit,
                        direction,
                        allUnits,
                        new HashSet<Unit>(),
                        result,
                        card
                    )
                );

                if (!result.moved)
                    break;
            }
        }

        Debug.Log("La onda expansiva terminó.");
    }

    private IEnumerator TryPushUnit(Unit unit, Vector2Int direction, List<Unit> allUnits, HashSet<Unit> processing, PushResult result, CardSO card)
    {
        if (unit == null || processing.Contains(unit))
        {
            result.moved = false;
            yield break;
        }

        processing.Add(unit);

        Vector2Int nextCell = unit.currentCell + direction;

        // Comprobar que exista la casilla.
        TileClick destination = FindTile(nextCell);

        if (destination == null)
        {
            // No existe casilla: intentar desplazamiento lateral.
            yield return StartCoroutine(
                TryLateralMove(
                    unit, direction, allUnits, result, card
                )
            );

            processing.Remove(unit);
            yield break;
        }

        // Buscar si hay otro personaje en esa casilla.
        Unit blockingUnit = allUnits.FirstOrDefault(other =>
            other != null &&
            other != unit &&
            other.currentCell == nextCell
        );

        if (blockingUnit != null)
        {
            if (blockingUnit.IsImmuneToCardEffects())
            {
                result.moved = false;
                processing.Remove(unit);
                yield break;
            }
            // Intentar empujar al personaje que bloquea.
            PushResult chainResult = new PushResult();

            yield return StartCoroutine(
                TryPushUnit(
                    blockingUnit,
                    direction,
                    allUnits,
                    processing,
                    chainResult,
                    card
                )
            );

            if (chainResult.moved)
            {
                yield return StartCoroutine(
                    unit.ForcedMoveTo(
                        nextCell,
                        0.2f
                    )
                );

                result.moved = true;
            }
            else
            {
                // Si no pudo empujarlo, buscar una salida lateral.
                yield return StartCoroutine(
                    TryLateralMove(
                        unit, direction, allUnits, result, card
                    )
                );
            }
        }
        else
        {
            // Casilla libre: mover normalmente.
            yield return StartCoroutine(
                unit.ForcedMoveTo(
                    nextCell,
                    0.2f
                )
            );

            result.moved = true;
        }

        if (!result.moved && unit != null)
        {
            unit.TakeDamage(1);
        }

        processing.Remove(unit);
    }

    private IEnumerator TryLateralMove(Unit unit, Vector2Int direction, List<Unit> allUnits, PushResult result, CardSO card)
    {
        // Direcciones perpendiculares al empuje.
        Vector2Int sideA = new Vector2Int(
            -direction.y,
            direction.x
        );

        Vector2Int sideB = new Vector2Int(
            direction.y,
            -direction.x
        );

        Vector2Int[] lateralDirections = { sideA, sideB };

        foreach (Vector2Int side in lateralDirections)
        {
            Vector2Int lateralCell = unit.currentCell + side;

            if (FindTile(lateralCell) == null)
                continue;

            bool occupiedByUnit = allUnits.Any(other =>
                other != null &&
                other != unit &&
                other.currentCell == lateralCell
            );

            if (occupiedByUnit)
                continue;

            yield return StartCoroutine(
                unit.ForcedMoveTo(
                    lateralCell,
                    0.2f
                )
            );

            result.moved = true;
            yield break;
        }

        result.moved = false;
    }

    private bool TeleportUnit(CardSO card, TileClick destination, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || destination == null ||
            target == null || owner == null || sourceUnit == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        // No permitir teletransportar a una unidad petrificada ni protegida por Baluarte Absoluto.
        if (target.isPetrified)
        {
            NotifyInvalidAction(owner, "No podés teletransportar una unidad petrificada.");
            return false;
        }

        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "No podés teletransportar una unidad bajo Baluarte Absoluto.");
            return false;
        }

        // Comprobar si el destino está ocupado.
        if (!destination.IsFree() && destination.unitInCell != target.gameObject)
        {
            NotifyInvalidAction(owner, "La casilla de destino está ocupada.");
            return false;
        }

        // Comprobar si el lanzador está dentro de un Nexus aliado.
        bool globalRange = EffectZone.IsUnitInsideNexus(sourceUnit);

        float distance = Vector2Int.Distance(
            sourceUnit.currentCell,
            destination.cellCoords
        );

        if (!globalRange && distance > card.distance)
        {
            NotifyInvalidAction(owner, "La casilla está fuera del alcance.");
            return false;
        }

        Vector2Int previousCell = target.currentCell;

        // Teletransportar instantáneamente.
        target.currentCell = destination.cellCoords;

        target.transform.position = new Vector3(
            destination.cellCoords.x,
            0.5f,
            destination.cellCoords.y
        );

        if (GridControler.Instance != null)
        {
            GridControler.Instance.MoveUnitOnGrid(target, previousCell, destination.cellCoords);
        }

        if (destination.hasTrap)
        {
            destination.TriggerTrap(target);
        }

        EffectZone.CheckFireMovement(target, destination.cellCoords);

        PlayCardEffect(card, destination.transform.position);

        Debug.Log(
            $"{sourceUnit.name} utilizó {card.cardName} y teletransportó a {target.name}."
        );

        return true;
    }

    private bool ApplyAscension(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        if (target == null)
        {
            NotifyInvalidAction(owner, "Seleccioná una unidad aliada objetivo.");
            return false;
        }

        if (target.owner == null || target.owner.ownerType != owner.ownerType)
        {
            NotifyInvalidAction(owner, "Solo podés aplicar Ascenso a una unidad aliada.");
            return false;
        }

        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "La unidad está protegida por Baluarte Absoluto.");
            return false;
        }

        float distance = Vector2.Distance(sourceUnit.currentCell, target.currentCell);
        if (distance > card.distance)
        {
            NotifyInvalidAction(owner, $"Objetivo fuera de alcance ({distance:F0}/{card.distance}).");
            return false;
        }

        int bonus = card.value > 0 ? card.value : 5;
        int maxTurns = card.duration > 0 ? card.duration : 5;
        target.ApplyAscension(bonus, maxTurns);
        PlayCardEffect(card, target.transform.position);
        return true;
    }

    private bool ApplyTeamHeal(CardSO card, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        int healAmount = card.value > 0 ? card.value : 4;
        if (sourceUnit.hasKalyarPassive && EffectZone.IsUnitInsideWaterZone(sourceUnit))
            healAmount += 1;

        int affected = 0;
        List<GameObject> allySnapshot = new List<GameObject>(owner.units);
        foreach (GameObject obj in allySnapshot)
        {
            if (obj == null) continue;
            Unit ally = obj.GetComponent<Unit>();
            if (ally == null || ally.IsImmuneToCardEffects()) continue;

            ally.Heal(healAmount);
            PlayCardEffect(card, ally.transform.position);
            affected++;
        }

        if (affected == 0)
        {
            NotifyInvalidAction(owner, "No hay aliados disponibles para curar.");
            return false;
        }

        return true;
    }

    private bool ApplyAbsoluteBulwark(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || owner == null)
            return false;

        if (!ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        if (target == null)
        {
            NotifyInvalidAction(owner, "Seleccioná la unidad objetivo del Baluarte Absoluto.");
            return false;
        }

        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "Esa unidad ya está bajo Baluarte Absoluto.");
            return false;
        }

        float distance = Vector2.Distance(sourceUnit.currentCell, target.currentCell);
        if (distance > card.distance)
        {
            NotifyInvalidAction(owner, $"Objetivo fuera de alcance ({distance:F0}/{card.distance}).");
            return false;
        }

        int rounds = card.duration > 0 ? card.duration : 2;
        target.ApplyBulwark(rounds);
        PlayCardEffect(card, target.transform.position);
        return true;
    }

    private TileClick FindTile(Vector2Int cell)
    {
        if (GridControler.Instance != null)
        {
            return GridControler.Instance.GetTile(cell);
        }

        TileClick[] tiles = FindObjectsByType<TileClick>();

        foreach (TileClick tile in tiles)
        {
            if (tile != null && tile.cellCoords == cell)
                return tile;
        }

        return null;
    }
}