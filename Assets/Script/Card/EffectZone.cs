
using System.Collections.Generic;
using UnityEngine;

public class EffectZone : MonoBehaviour
{
    [Header("Configuración")]
    public CardSO cardData;
    public int turnsRemaining;

    private TileClick centerTile;
    private bool initialized;


    [Header("Visualización de la zona")]
    public Color zoneColor = new Color(0.2f, 0.6f, 1f, 0.4f);

    private Renderer[] affectedRenderers;
    private MaterialPropertyBlock propertyBlock;
    private HashSet<Unit> unitsDamagedThisTurn = new HashSet<Unit>();

    private PlayerResources zoneOwner;

    private HashSet<PlayerResources> nexusDiscountUsed =
        new HashSet<PlayerResources>();




    private Dictionary<Renderer, Color> originalColors =
    new Dictionary<Renderer, Color>();

    public GameObject effect;

    public void Initialize(CardSO card, TileClick tile, PlayerResources owner)
    {
        if (card == null || tile == null)
            return;

        cardData = card;
        centerTile = tile;
        zoneOwner = owner;
        turnsRemaining = card.duration;
        initialized = true;


        if (effect != null)
        {
            ParticleSystem particles = effect.GetComponent<ParticleSystem>();

            if (particles != null)
                particles.Play();
        }

        Debug.Log($"Zona {card.cardName} creada.");
    }
    // Comprueba si una unidad está dentro de la zona.
    public bool ContainsUnit(Unit unit)
    {
        if (!initialized || unit == null || centerTile == null)
            return false;

        return ContainsCell(unit.currentCell);
    }

    // Bonus de ataque para las unidades del elemento favorecido.
    public int GetAttackBonus(Unit unit)
    {
        if (unit == null || cardData == null || unit.IsImmuneToCardEffects())
            return 0;

        // La unidad debe estar dentro de la zona.
        if (!ContainsUnit(unit))
            return 0;

        // Solo beneficia al elemento configurado.
        if (unit.HasElement != cardData.favoredElement)
            return 0;

        // Verificamos que la zona tenga bonus de ataque.
        if (cardData.effectForFavoredElement != ZoneEffectType.AttackBonus)
            return 0;

        return cardData.value;
    }

    // Multiplicador de movimiento para los demás elementos.
    public float GetMovementMultiplier(Unit unit)
    {
        if (unit == null || cardData == null)
            return 1f;

        // La unidad debe estar dentro de esta zona.
        if (!ContainsUnit(unit))
            return 1f;

        // Las unidades de Agua no reciben penalización.
        if (unit.HasElement == Element.Water)
            return 1f;

        // Los demás elementos tienen la mitad de movimiento.
        return 0.5f;
    }

    public void EndTurn()
    {
        if (!initialized)
            return;

        turnsRemaining--;

        if (turnsRemaining <= 0)
        {
            RestoreZoneColors();

            Debug.Log($"La zona {cardData.cardName} desapareció.");

            Destroy(gameObject);
        }
    }

    public static float GetMovementMultiplierFromZones(Unit unit)
    {
        if (unit == null)
            return 1f;

        EffectZone[] zones =
            FindObjectsByType<EffectZone>();

        float multiplier = 1f;

        foreach (EffectZone zone in zones)
        {
            if (zone == null)
                continue;

            // Si una zona reduce el movimiento, aplicamos la penalización.
            multiplier = Mathf.Min(
                multiplier,
                zone.GetMovementMultiplier(unit)
            );
        }

        return multiplier;
    }

    public static int GetMovementRange(Unit unit)
    {
        if (unit == null)
            return 0;

        float multiplier = GetMovementMultiplierFromZones(unit);

        return Mathf.Max(
            0,
            Mathf.FloorToInt(unit.movementRange * multiplier)
        );
    }

    // Comprueba si una casilla está dentro del área de la zona.
    public bool ContainsCell(Vector2Int cell)
    {
        if (!initialized || centerTile == null || cardData == null)
            return false;

        int radius = Mathf.Max(0, (cardData.areaSize - 1) / 2);

        int dx = Mathf.Abs(cell.x - centerTile.cellCoords.x);
        int dy = Mathf.Abs(cell.y - centerTile.cellCoords.y);

        return dx <= radius && dy <= radius;
    }


    // Comprueba si una unidad recibe penalización de movimiento
    // al intentar llegar a una casilla.
    public static bool IsInsideMovementPenalty(Unit unit, Vector2Int destination)
    {
        if (unit == null)
            return false;

        EffectZone[] zones =
            FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            // La unidad debe ser de un elemento distinto al favorecido.
            if (unit.HasElement == zone.cardData.favoredElement)
                continue;

            // La zona debe tener configurada la reducción de movimiento.
            if (zone.cardData.effectForOtherElements !=
                ZoneEffectType.ReduceMovement)
                continue;

            if (zone.ContainsCell(destination))
                return true;
        }

        return false;
    }

    public static int GetTotalAttackBonus(Unit unit)
    {
        if (unit == null)
            return 0;

        int totalBonus = 0;

        EffectZone[] zones =
            FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null)
                continue;

            totalBonus += zone.GetAttackBonus(unit);
        }

        return totalBonus;
    }

    private void PaintZone()
    {
        if (centerTile == null)
            return;

        TileClick[] cells =
            FindObjectsByType<TileClick>();

        propertyBlock = new MaterialPropertyBlock();

        foreach (TileClick cell in cells)
        {
            if (cell == null || !ContainsCell(cell.cellCoords))
                continue;

            Renderer cellRenderer = cell.GetComponent<Renderer>();

            if (cellRenderer == null)
                continue;

            // Guardar el color original.
            if (!originalColors.ContainsKey(cellRenderer))
            {
                Color originalColor = cellRenderer.material.HasProperty("_BaseColor")
                    ? cellRenderer.material.GetColor("_BaseColor")
                    : cellRenderer.material.color;

                originalColors.Add(cellRenderer, originalColor);
            }

            cellRenderer.GetPropertyBlock(propertyBlock);

            propertyBlock.SetColor("_Color", zoneColor);
            propertyBlock.SetColor("_BaseColor", zoneColor);

            cellRenderer.SetPropertyBlock(propertyBlock);
        }
    }

    private void RestoreZoneColors()
    {
        foreach (var item in originalColors)
        {
            if (item.Key == null)
                continue;

            item.Key.SetPropertyBlock(null);
        }

        originalColors.Clear();
    }

    public static bool IsUnitInsideWaterZone(Unit unit)
    {
        if (unit == null)
            return false;

        EffectZone[] zones =
            FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            // Comprobamos que sea una zona de Agua.
            if (zone.cardData.favoredElement != Element.Water)
                continue;

            if (zone.ContainsUnit(unit))
                return true;
        }

        return false;
    }


    // cálculo de movimiento
    public static int GetMovementRange(Unit unit, Vector2Int destination)
    {
        if (unit == null || unit.isBulwarkProtected)
            return 0;

        int availableMovement = unit.movementRange;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            if (!zone.ContainsCell(destination))
                continue;

            if (unit.HasElement == zone.cardData.favoredElement)
                continue;

            if (zone.cardData.effectForOtherElements != ZoneEffectType.ReduceMovement)
                continue;

            int zoneMovement = availableMovement;

            // Ondas Resonantes (Agua): reduce el movimiento a la mitad.
            if (zone.cardData.elements == Element.Water || zone.cardData.favoredElement == Element.Water)
            {
                zoneMovement = Mathf.FloorToInt(unit.movementRange * 0.5f);
            }

            // Bastión Ancestral (Tierra): reduce el movimiento en 1.
            else if (zone.cardData.elements == Element.Earth || zone.cardData.favoredElement == Element.Earth)
            {
                zoneMovement = Mathf.Max(0, unit.movementRange - 1);
            }

            availableMovement = Mathf.Min(availableMovement, zoneMovement);
        }

        return availableMovement;
    }


    // daño del Dominio de las Cenizas
    public static void CheckFireMovement(Unit unit, Vector2Int destination)
    {
        if (unit == null || unit.HasElement == Element.Fire || unit.IsImmuneToCardEffects())
            return;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            if (zone.cardData.elements != Element.Fire && zone.cardData.favoredElement != Element.Fire)
                continue;

            if (zone.cardData.effectForOtherElements != ZoneEffectType.DamageOnMove)
                continue;

            if (!zone.ContainsCell(destination))
                continue;

            if (zone.unitsDamagedThisTurn.Contains(unit))
                continue;

            zone.unitsDamagedThisTurn.Add(unit);

            unit.TakeDamage(1);

            Debug.Log(
                $"¡Dominio de las Cenizas! {unit.name} recibió 1 de daño."
            );
        }
    }


    //   reinicio del registro
    public static void ResetMovementEffects()
    {
        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null)
                continue;

            zone.unitsDamagedThisTurn.Clear();
        }
    }

    public static void ApplyEndTurnEffects(Unit unit)
    {
        if (unit == null || unit.IsImmuneToCardEffects())
            return;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            if (!zone.ContainsUnit(unit))
                continue;

            // Ondas Resonantes: Agua recupera vida.
            if (unit.HasElement == Element.Water &&
                zone.cardData.favoredElement == Element.Water &&
                zone.cardData.effectForFavoredElement == ZoneEffectType.Heal)
            {
                unit.Heal(zone.cardData.value);
                Debug.Log($"¡Ondas Resonantes! {unit.name} recuperó vida.");
            }

            // Bastión Ancestral: Tierra obtiene escudo.
            if (unit.HasElement == Element.Earth &&
                zone.cardData.favoredElement == Element.Earth &&
                zone.cardData.effectForFavoredElement == ZoneEffectType.Shield)
            {
                unit.AddShield(zone.cardData.value);
                Debug.Log($"¡Bastión Ancestral! {unit.name} obtuvo escudo.");
            }
        }
    }

    public static int GetNexusDiscount(Unit unit, CardSO card)
    {
        if (unit == null || card == null || unit.owner == null || unit.IsImmuneToCardEffects())
            return 0;

        // El Nexus solo reduce cartas de Agua, Fuego o Tierra.
        if (card.elements != Element.Water &&
            card.elements != Element.Fire &&
            card.elements != Element.Earth)
            return 0;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            if (zone.cardData.elements != Element.All)
                continue;

            if (zone.cardData.effectForFavoredElement != ZoneEffectType.ManaDiscount)
                continue;

            // Solo beneficia al jugador que creó la zona.
            if (zone.zoneOwner != unit.owner)
                continue;

            if (!zone.ContainsUnit(unit))
                continue;

            // El descuento ya fue utilizado durante este turno.
            if (zone.nexusDiscountUsed.Contains(unit.owner))
                continue;

            return 1;
        }

        return 0;
    }

    public static void RegisterNexusCardUse(Unit unit, CardSO card)
    {
        if (unit == null || card == null || unit.owner == null)
            return;

        if (card.elements != Element.Water &&
            card.elements != Element.Fire &&
            card.elements != Element.Earth)
            return;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            if (zone.cardData.elements != Element.All)
                continue;

            if (zone.cardData.effectForFavoredElement != ZoneEffectType.ManaDiscount)
                continue;

            if (zone.zoneOwner != unit.owner)
                continue;

            if (!zone.ContainsUnit(unit))
                continue;

            if (zone.nexusDiscountUsed.Contains(unit.owner))
                continue;

            zone.nexusDiscountUsed.Add(unit.owner);

            Debug.Log(
                $"¡Nexus de Convergencia! {unit.name} utilizó el descuento de maná."
            );

            return;
        }
    }

    public static void ResetNexusDiscount(PlayerResources owner)
    {
        if (owner == null)
            return;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null)
                continue;

            zone.nexusDiscountUsed.Remove(owner);
        }
    }

    public static bool IsUnitInsideNexus(Unit unit)
    {
        if (unit == null || unit.owner == null)
            return false;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            // Tiene que ser un Nexus de Convergencia.
            if (zone.cardData.elements != Element.All)
                continue;

            if (zone.cardData.effectForFavoredElement != ZoneEffectType.ManaDiscount)
                continue;

            // El Nexus debe pertenecer al jugador de la unidad.
            if (zone.zoneOwner != unit.owner)
                continue;

            // La unidad que utiliza la carta debe estar dentro.
            if (zone.ContainsUnit(unit))
                return true;
        }

        return false;
    }

    public static bool IsUnitInsideEarthBastion(Unit unit)
    {
        if (unit == null)
            return false;

        EffectZone[] zones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in zones)
        {
            if (zone == null || zone.cardData == null)
                continue;

            bool isEarthZone = zone.cardData.favoredElement == Element.Earth ||
                               zone.cardData.elements == Element.Earth;

            if (!isEarthZone)
                continue;

            if (zone.ContainsUnit(unit))
                return true;
        }

        return false;
    }


}
