using System.Collections.Generic;
using UnityEngine;

public class PlayerResources : MonoBehaviour
{
    public static PlayerResources Instance;

    public Owner ownerType; // Player o AI
    public string ownerName;
    public int currentPoints;
    public int maxPoints = 8;
    public int turnNumber = 1;
    public int pendingManaPenalty = 0;

    public Unit selectedUnit;

    public List<GameObject> units = new List<GameObject>();
    public CommanderSO activeCommanderData;

    [Header("HUD de Jugador")]
    [SerializeField] private TMPro.TextMeshProUGUI playerNameHudText;

    private void Awake()
    {
        // Evitar que el PlayerResources de la IA pise el singleton del jugador.
        if (ownerType == Owner.Player || Instance == null)
        {
            Instance = this;
        }

        if (ownerType == Owner.Player)
        {
            SyncPlayerProfileName();
        }
    }

    public void SyncPlayerProfileName()
    {
        ownerName = PlayerProfileService.GetPlayerName();

        if (playerNameHudText == null)
        {
            GameObject hudNameObj = GameObject.Find("Canvas/Panel/Panel-name/Text (TMP)");
            if (hudNameObj != null)
                playerNameHudText = hudNameObj.GetComponent<TMPro.TextMeshProUGUI>();
        }

        if (playerNameHudText != null)
            playerNameHudText.text = ownerName;
    }

    public void SelectUnit(Unit unit)
    {
        if (unit == null)
            return;

        if (TurnManager.Instance != null && TurnManager.Instance.IsGameOver)
            return;

        // Evitar seleccionar unidades del enemigo.
        if (unit.owner != this)
        {
            Debug.Log("No podés seleccionar unidades enemigas.");
            return;
        }

        // Si había una unidad seleccionada, desmarcarla.
        if (selectedUnit != null)
            selectedUnit.SetSelected(false);

        // Actualizar la nueva unidad seleccionada.
        selectedUnit = unit;
        selectedUnit.SetSelected(true);
        GridCellHighlighter.RefreshBoardVisuals();

        Debug.Log($"Unidad seleccionada: {selectedUnit.name}");
    }

    public void TryMoveOrAttack(Vector2Int targetCell)
    {
        if (selectedUnit == null) return;

        if (selectedUnit.isPetrified)
        {
            Debug.Log("Esta unidad está petrificada y no puede moverse.");
            CombatToastUI.Show("Esta unidad está petrificada y no puede moverse.");
            return;
        }

        if (selectedUnit.isBulwarkProtected)
        {
            Debug.Log("Esta unidad está bajo Baluarte Absoluto y no puede moverse.");
            CombatToastUI.Show("Esta unidad está bajo Baluarte Absoluto y no puede moverse.");
            return;
        }

        if (!selectedUnit.hasMovedThisTurn)
        {
            selectedUnit.MoveTo(targetCell);
        }
        else
        {
            Debug.Log("Esta unidad ya se movió en este turno.");
            CombatToastUI.Show("Esta unidad ya se movió en este turno.");
        }
    }

    public void ResetTurn()
    {
        units.RemoveAll(unit => unit == null);

        foreach (GameObject unit in units)
        {
            Unit und = unit.GetComponent<Unit>();
            if (und == null) continue;

            if (und.marker != null)
                und.marker.SetActive(false);

            und.hasMovedThisTurn = false;
        }

        selectedUnit = null;
        GridCellHighlighter.RefreshBoardVisuals();
    }

    public void RegisterUnit(GameObject unit)
    {
        if (unit != null && !units.Contains(unit))
        {
            units.Add(unit);
        }
    }

    public void UnregisterUnit(GameObject unit)
    {
        if (unit == null)
            return;

        if (selectedUnit != null && selectedUnit.gameObject == unit)
        {
            selectedUnit = null;
        }

        units.Remove(unit);
    }

    public Unit GetCommanderUnit()
    {
        units.RemoveAll(unit => unit == null);

        foreach (GameObject unitObj in units)
        {
            if (unitObj == null) continue;

            Commander commander = unitObj.GetComponent<Commander>();
            if (commander != null)
                return commander;
        }

        return units.Count > 0 && units[0] != null
            ? units[0].GetComponent<Unit>()
            : null;
    }

    public void StartTurn(bool isFirstPlayer)
    {
        units.RemoveAll(unit => unit == null);

        EffectZone.ResetMovementEffects();
        EffectZone.ResetNexusDiscount(this);

        if (turnNumber == 1)
        {
            currentPoints = isFirstPlayer ? 1 : 2;
        }
        else
        {
            int summonedBonus = Mathf.Min(3, CountSummonedUnits());
            int commanderManaBonus = GetCommanderManaBonus();
            currentPoints += 2 + summonedBonus + commanderManaBonus;
            if (currentPoints > maxPoints)
                currentPoints = maxPoints;

            if (summonedBonus > 0 && ownerType == Owner.Player)
            {
                BattleLogUI.Log($"{ownerName} recibe +{summonedBonus} PC por unidades en campo.", BattleLogUI.LogCategory.System);
            }
        }

        if (pendingManaPenalty > 0)
        {
            currentPoints = Mathf.Max(0, currentPoints - pendingManaPenalty);
            BattleLogUI.Log($"{ownerName} pierde {pendingManaPenalty} PC por Bobina Oculta.", BattleLogUI.LogCategory.System);
            pendingManaPenalty = 0;
        }

        // Pasivas que se activan al comenzar el turno.
        foreach (GameObject unitObject in units)
        {
            if (unitObject == null) continue;

            Unit unit = unitObject.GetComponent<Unit>();

            if (unit == null) continue;

            // Reiniciar pasivas por turno de esta unidad.
            unit.ResetTurnPassives();

            if (unit.isPetrified) continue;

            if (unit.hasKalyarPassive &&
                EffectZone.IsUnitInsideWaterZone(unit))
            {
                unit.Heal(1);

                Debug.Log($"{unit.name}: Corriente Vital activada.");
            }
        }

        Debug.Log($"Turno {turnNumber} de {ownerName}: {currentPoints} PC disponibles");
    }

    public int GetCommanderDamageBonus()
    {
        Unit com = GetCommanderUnit();
        return activeCommanderData != null && com != null && com.health > 0 ? activeCommanderData.bonusDamage : 0;
    }

    public int GetCommanderHealBonus()
    {
        Unit com = GetCommanderUnit();
        return activeCommanderData != null && com != null && com.health > 0 ? activeCommanderData.bonusHeal : 0;
    }

    public int GetCommanderManaBonus()
    {
        Unit com = GetCommanderUnit();
        return activeCommanderData != null && com != null && com.health > 0 ? activeCommanderData.bonusManaPerTurn : 0;
    }

    public int GetCommanderExtraMoves()
    {
        Unit com = GetCommanderUnit();
        return activeCommanderData != null && com != null && com.health > 0 ? activeCommanderData.extraMovesPerTurn : 0;
    }

    public int CountSummonedUnits()
    {
        Unit commander = GetCommanderUnit();
        int count = 0;
        for (int i = 0; i < units.Count; i++)
        {
            if (units[i] == null) continue;
            Unit u = units[i].GetComponent<Unit>();
            if (u != null && u != commander && u.health > 0)
                count++;
        }
        return count;
    }

    public bool SpendPoints(int cost)
    {
        if (currentPoints >= cost)
        {
            currentPoints -= cost;
            Debug.Log($"{ownerName} gastó {cost} PC. Restan {currentPoints}");
            return true;
        }
        else
        {
            Debug.Log($"{ownerName} no tiene suficientes PC");
            return false;
        }
    }

    public void EndTurn()
    {
        units.RemoveAll(unit => unit == null);

        ActivateZoneEndTurnEffects();
        ActivateSagePassive();

        turnNumber++;
        ResetTurn();
    }

    private void ActivateSagePassive()
    {
        foreach (GameObject unitObject in units)
        {
            if (unitObject == null)
                continue;

            Unit sage = unitObject.GetComponent<Unit>();

            if (sage == null)
                continue;

            if (!sage.hasSagePassive)
                continue;

            // Si se movió o está petrificado, no activa la pasiva.
            if (sage.hasMovedThisTurn || sage.isPetrified)
                continue;

            // El Sabio recibe 1 punto de escudo.
            sage.AddShield(1);

            Debug.Log(
                $"¡Fortaleza Ancestral! {sage.name} obtiene 1 punto de escudo."
            );

            // Buscar aliados adyacentes.
            foreach (GameObject allyObject in units)
            {
                if (allyObject == null)
                    continue;

                Unit ally = allyObject.GetComponent<Unit>();

                if (ally == null || ally == sage)
                    continue;

                int distance =
                    Mathf.Abs(sage.currentCell.x - ally.currentCell.x) +
                    Mathf.Abs(sage.currentCell.y - ally.currentCell.y);

                // Adyacencia ortogonal.
                if (distance == 1)
                {
                    ally.AddShield(1);

                    Debug.Log(
                        $"¡Fortaleza Ancestral! {ally.name} " +
                        "recibe 1 punto de escudo."
                    );
                }
            }
        }
    }

    private void ActivateZoneEndTurnEffects()
    {
        foreach (GameObject unitObject in units)
        {
            if (unitObject == null)
                continue;

            Unit unit = unitObject.GetComponent<Unit>();

            if (unit == null)
                continue;

            EffectZone.ApplyEndTurnEffects(unit);
        }
    }
}
