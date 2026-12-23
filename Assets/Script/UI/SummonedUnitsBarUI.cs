using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Instancia tarjetas Prefab de unidades invocadas debajo del HUD del Comandante (Jugador o IA).
/// </summary>
public class SummonedUnitsBarUI : MonoBehaviour
{
    [SerializeField] private Owner barOwner = Owner.Player;
    [SerializeField] private Transform slotsContainer;
    [SerializeField] private SummonedUnitSlot slotPrefab;

    private readonly List<SummonedUnitSlot> spawnedSlots = new List<SummonedUnitSlot>();
    private float nextRefreshTime;

    private void Update()
    {
        if (Time.unscaledTime < nextRefreshTime)
            return;

        nextRefreshTime = Time.unscaledTime + 0.15f;
        Refresh();
    }

    /// <summary>Sincroniza las tarjetas laterales con las unidades invocadas vivas del bando configurado.</summary>
    public void Refresh()
    {
        if (slotsContainer == null || slotPrefab == null || Manager.Instance == null)
            return;

        PlayerResources ownerRes = barOwner == Owner.Player
            ? Manager.Instance.player
            : Manager.Instance.enemy;

        if (ownerRes == null)
            return;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
                Destroy(spawnedSlots[i].gameObject);
        }
        spawnedSlots.Clear();

        Unit commander = ownerRes.GetCommanderUnit();

        for (int i = 0; i < ownerRes.units.Count; i++)
        {
            GameObject unitObj = ownerRes.units[i];
            if (unitObj == null) continue;

            Unit u = unitObj.GetComponent<Unit>();
            if (u == null || u == commander || u.health <= 0)
                continue;

            SummonedUnitSlot slot = Instantiate(slotPrefab, slotsContainer);
            bool isSelected = barOwner == Owner.Player && ownerRes.selectedUnit == u;
            slot.Bind(u, isSelected);
            spawnedSlots.Add(slot);
        }
    }
}
