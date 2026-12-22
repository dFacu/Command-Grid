using System.Collections.Generic;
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

    /// <summary>Muestra en consola y en el toast de combate un motivo de jugada inválida.</summary>
    public void NotifyInvalidAction(PlayerResources owner, string message)
    {
        Debug.Log(message);
        if (owner != null && owner.ownerType == Owner.Player)
            CombatToastUI.Show(message);
    }

    /// <summary>Comprueba que la unidad origen exista, pueda actuar y domine el elemento de la carta.</summary>
    public bool ValidateSourceCanCast(CardSO card, PlayerResources owner, Unit sourceUnit)
    {
        if (sourceUnit == null)
        {
            NotifyInvalidAction(owner, "Debés seleccionar una unidad aliada para usar esta carta.");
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

    /// <summary>Valida origen, existencia, bando, inmunidad y alcance sobre una unidad objetivo.</summary>
    public bool ValidateUnitTarget(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit, string missingMsg, bool requireAlly, bool checkRange)
    {
        if (card == null || owner == null || !ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        if (target == null)
        {
            NotifyInvalidAction(owner, missingMsg);
            return false;
        }
        if (target.owner == null || (requireAlly && target.owner.ownerType != owner.ownerType))
        {
            NotifyInvalidAction(owner, "Solo podés usar esta carta sobre una unidad aliada.");
            return false;
        }
        if (target.IsImmuneToCardEffects())
        {
            NotifyInvalidAction(owner, "La unidad está protegida por Baluarte Absoluto.");
            return false;
        }
        if (checkRange)
        {
            float dist = Vector2.Distance(sourceUnit.currentCell, target.currentCell);
            if (dist > card.distance)
            {
                NotifyInvalidAction(owner, $"Objetivo fuera de alcance ({dist:F0}/{card.distance}).");
                return false;
            }
        }
        return true;
    }

    /// <summary>Valida origen, existencia y alcance sobre una casilla objetivo.</summary>
    public bool ValidateTileTarget(CardSO card, TileClick tile, PlayerResources owner, Unit sourceUnit, string missingMsg, bool checkRange)
    {
        if (card == null || owner == null || !ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        if (tile == null)
        {
            NotifyInvalidAction(owner, missingMsg);
            return false;
        }
        if (checkRange)
        {
            float dist = Vector2.Distance(sourceUnit.currentCell, tile.cellCoords);
            if (dist > card.distance)
            {
                NotifyInvalidAction(owner, "La casilla está fuera del alcance de la carta.");
                return false;
            }
        }
        return true;
    }

    /// <summary>Enruta la carta jugada hacia el método de efecto correspondiente.</summary>
    public bool PlayExecuter(CardSO card, TileClick tile, Unit target, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (card == null) return false;

        switch (card.effectType)
        {
            case EffectType.SpawnUnit: return SpawnUnit(card, tile, owner);
            case EffectType.Petrify: return PetrifyEnemies(card, owner, targetOwner);
            case EffectType.Damage: return DamageEnemy(card, target, owner, sourceUnit);
            case EffectType.Heal: return HealUnit(card, target, owner, sourceUnit);
            case EffectType.Trap: return PlaceTrap(card, tile, owner, sourceUnit);
            case EffectType.Terrain: return PlaceZone(card, tile, owner, sourceUnit);
            case EffectType.DamageArea: return DamageArea(card, tile, owner, targetOwner, sourceUnit);
            case EffectType.Shield: return AddShield(card, target, owner, sourceUnit);
            case EffectType.Knockback: return CardDisplacementEffects.ApplyKnockback(this, card, tile, owner, targetOwner, sourceUnit);
            case EffectType.Teleport: return CardDisplacementEffects.TeleportUnit(this, card, tile, target, owner, sourceUnit);
            case EffectType.Ascension: return CardSpecialEffects.ApplyAscension(this, card, target, owner, sourceUnit);
            case EffectType.TeamHeal: return CardSpecialEffects.ApplyTeamHeal(this, card, owner, sourceUnit);
            case EffectType.AbsoluteBulwark: return CardSpecialEffects.ApplyAbsoluteBulwark(this, card, target, owner, sourceUnit);
            case EffectType.Obstacle: return CardSpecialEffects.PlaceObstacle(this, card, tile, owner, sourceUnit);
            case EffectType.Earthquake: return CardSpecialEffects.CastEarthquake(this, card, owner, targetOwner, sourceUnit);
        }
        return false;
    }

    /// <summary>Valida origen, elemento y protecciones antes de elegir destino de teletransporte.</summary>
    public bool CanPrepareTeleport(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (card == null || owner == null || !ValidateSourceCanCast(card, owner, sourceUnit))
            return false;

        if (target == null)
        {
            NotifyInvalidAction(owner, "Primero seleccioná la unidad que querés teletransportar.");
            return false;
        }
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
        return true;
    }

    /// <summary>Instancia el efecto visual de partículas de la carta en el tablero.</summary>
    public void PlayCardEffect(CardSO card, Vector3 position)
    {
        if (card == null || card.particlePrefab == null) return;
        GameObject effect = Instantiate(card.particlePrefab, position, Quaternion.identity);
        Destroy(effect, 5f);
    }

    /// <summary>Calcula el daño final sumando bonos de zona, pasivas, Ascenso y Comandante.</summary>
    public int CalculateDamage(CardSO card, Unit sourceUnit)
    {
        int bonus = EffectZone.GetTotalAttackBonus(sourceUnit);
        if (sourceUnit != null)
        {
            if (sourceUnit.hasHeraldoPassive && card.elements == Element.Fire)
                bonus += 1;
            bonus += sourceUnit.GetAscensionDamageBonus();
            if (sourceUnit.owner != null)
                bonus += sourceUnit.owner.GetCommanderDamageBonus();
        }
        return card.value + bonus;
    }

    /// <summary>Invoca una unidad aliada en una casilla válida del tablero.</summary>
    private bool SpawnUnit(CardSO card, TileClick tile, PlayerResources owner)
    {
        if (card == null || owner == null) return false;
        if (tile == null || card.prefab == null)
        {
            NotifyInvalidAction(owner, "Seleccioná una casilla válida para invocar.");
            return false;
        }
        if (GridControler.Instance == null || !GridControler.Instance.CanSpawnUnitAt(tile.cellCoords, owner))
        {
            NotifyInvalidAction(owner, "Solo podés invocar unidades en tu zona base o alrededor de tu Comandante.");
            return false;
        }
        if (!GridControler.Instance.AddObjectToGrid(card.prefab, tile.cellCoords, owner))
        {
            NotifyInvalidAction(owner, "No se pudo invocar la unidad en esa casilla.");
            return false;
        }
        PlayCardEffect(card, tile.transform.position);
        return true;
    }

    /// <summary>Petrifica a todas las unidades rivales no protegidas por los turnos indicados.</summary>
    private bool PetrifyEnemies(CardSO card, PlayerResources owner, PlayerResources targets)
    {
        if (card == null || owner == null || targets == null) return false;

        bool affectedAny = false;
        foreach (GameObject unitObj in new List<GameObject>(targets.units))
        {
            if (unitObj == null) continue;
            Unit u = unitObj.GetComponent<Unit>();
            if (u == null || u.owner == null || u.owner.ownerType == owner.ownerType || u.IsImmuneToCardEffects())
                continue;
            u.Petrify(card.value);
            affectedAny = true;
        }

        if (affectedAny) PlayCardEffect(card, new Vector3(4, 1, 2));
        else NotifyInvalidAction(owner, "No hay enemigos válidos para petrificar.");
        return affectedAny;
    }

    /// <summary>Aplica daño directo a un enemigo, bonificaciones elementales/de zona y efectos al impactar.</summary>
    private bool DamageEnemy(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná un enemigo válido.", requireAlly: false, checkRange: true))
            return false;
        if (target.owner.ownerType == owner.ownerType)
        {
            NotifyInvalidAction(owner, "No podés atacar a una unidad aliada.");
            return false;
        }

        int damageTotal = CalculateDamage(card, sourceUnit);
        if (card.cardName == "Puño de Roca" && IsNearWallOrObstacle(target.currentCell))
            damageTotal += 1;
        else if (card.cardName == "Chorro a Presión" && EffectZone.IsUnitInsideWaterZone(target))
            damageTotal += 1;
        else if (card.cardName == "Lanza Glacial")
        {
            if (EffectZone.IsUnitInsideWaterZone(target)) damageTotal += 2;
            target.Petrify(1);
        }

        damageTotal = CardElementalEffects.ComputeElementalDamage(card, target, sourceUnit, damageTotal);

        sourceUnit.PlayAttackLunge(target.transform.position);
        target.TakeDamage(damageTotal);
        CardElementalEffects.ApplyPostHitEffects(card, target, owner);
        if (card.cardName == "Resaca")
            CardDisplacementEffects.PullUnitTowards(target, sourceUnit);

        PlayCardEffect(card, target.transform.position + new Vector3(0f, 0f, -0.2f));
        return true;
    }

    /// <summary>Cura a una unidad aliada aplicando pasivas de zona y Comandante.</summary>
    private bool HealUnit(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná una unidad aliada para curar.", requireAlly: true, checkRange: true))
            return false;

        int healingAmount = card.value;
        if (sourceUnit.hasKalyarPassive && EffectZone.IsUnitInsideWaterZone(sourceUnit))
            healingAmount += 1;
        healingAmount += owner.GetCommanderHealBonus();

        target.Heal(healingAmount);
        if (card.cardName == "Marea Renovadora" && target == owner.GetCommanderUnit())
        {
            owner.currentPoints = Mathf.Min(owner.maxPoints, owner.currentPoints + 1);
            BattleLogUI.Log($"{owner.ownerName} gana +1 PC por Marea Renovadora.", BattleLogUI.LogCategory.Player);
        }

        PlayCardEffect(card, target.transform.position + new Vector3(0f, -0.2f, 0f));
        return true;
    }

    /// <summary>Coloca una trampa oculta (daño o inmovilización) en una casilla libre.</summary>
    private bool PlaceTrap(CardSO card, TileClick tile, PlayerResources owner, Unit sourceUnit)
    {
        bool globalRange = sourceUnit != null && EffectZone.IsUnitInsideEarthBastion(sourceUnit);
        if (!ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para la trampa.", checkRange: !globalRange))
            return false;
        if (tile.hasTrap)
        {
            NotifyInvalidAction(owner, "Esta casilla ya tiene una trampa.");
            return false;
        }

        tile.hasTrap = true;
        tile.trapDamage = Mathf.Max(1, card.value);
        tile.trapImmobilizes = card.cardName == "Arenas Movedizas" || card.cardName == "Espejo de Hielo";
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
        return true;
    }

    /// <summary>Crea una zona elemental persistente sobre el tablero.</summary>
    private bool PlaceZone(CardSO card, TileClick tile, PlayerResources owner, Unit sourceUnit)
    {
        if (!ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para la zona.", checkRange: true))
            return false;

        GameObject zoneObj = new GameObject($"Zone_{card.cardName}");
        zoneObj.transform.position = tile.transform.position;
        EffectZone zone = zoneObj.AddComponent<EffectZone>();
        zone.Initialize(card, tile, owner);

        PlayCardEffect(card, tile.transform.position);
        return true;
    }

    /// <summary>Aplica daño en área (cruz, cuadrado, círculo o línea) alrededor de la casilla objetivo.</summary>
    private bool DamageArea(CardSO card, TileClick tile, PlayerResources owner, PlayerResources targetOwner, Unit sourceUnit)
    {
        if (targetOwner == null) return false;
        if (!ValidateTileTarget(card, tile, owner, sourceUnit, "Seleccioná una casilla válida para el ataque en área.", checkRange: true))
            return false;

        int damageTotal = CalculateDamage(card, sourceUnit);
        bool hitAny = false;
        foreach (GameObject unitObj in new List<GameObject>(targetOwner.units))
        {
            if (unitObj == null) continue;
            Unit target = unitObj.GetComponent<Unit>();
            if (target == null || target.IsImmuneToCardEffects()) continue;

            if (GridControler.IsWithinArea(tile.cellCoords, target.currentCell, card.areaShape, card.areaSize))
            {
                target.TakeDamage(damageTotal);
                hitAny = true;
            }
        }

        if (!hitAny)
        {
            NotifyInvalidAction(owner, "No hay enemigos en el área seleccionada.");
            return false;
        }
        PlayCardEffect(card, tile.transform.position);
        return true;
    }

    /// <summary>Otorga escudo protector a la unidad objetivo.</summary>
    private bool AddShield(CardSO card, Unit target, PlayerResources owner, Unit sourceUnit)
    {
        if (!ValidateUnitTarget(card, target, owner, sourceUnit, "Seleccioná una unidad aliada para darle escudo.", requireAlly: true, checkRange: true))
            return false;

        target.AddShield(card.value);
        PlayCardEffect(card, target.transform.position);
        return true;
    }

    /// <summary>Indica si una celda está en el borde del tablero o junto a un obstáculo.</summary>
    private static bool IsNearWallOrObstacle(Vector2Int cell)
    {
        if (GridControler.Instance == null) return false;
        if (cell.x <= 0 || cell.x >= GridControler.Instance.width - 1 || cell.y <= 0 || cell.y >= GridControler.Instance.height - 1)
            return true;

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        for (int i = 0; i < dirs.Length; i++)
        {
            TileClick n = GridControler.Instance.GetTile(cell + dirs[i]);
            if (n != null && n.hasObstacle) return true;
        }
        return false;
        }
}
