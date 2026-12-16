using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Instancia tarjetas Prefab de unidades invocadas debajo del HUD del Comandante.
/// </summary>
public class SummonedUnitsBarUI : MonoBehaviour
{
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

    public void Refresh()
    {
        if (slotsContainer == null || slotPrefab == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
                Destroy(spawnedSlots[i].gameObject);
        }
        spawnedSlots.Clear();

        PlayerResources player = Manager.Instance.player;
        Unit commander = player.GetCommanderUnit();

        for (int i = 0; i < player.units.Count; i++)
        {
            GameObject unitObj = player.units[i];
            if (unitObj == null) continue;

            Unit u = unitObj.GetComponent<Unit>();
            if (u == null || u == commander || u.health <= 0)
                continue;

            SummonedUnitSlot slot = Instantiate(slotPrefab, slotsContainer);
            slot.Bind(u, player.selectedUnit == u);
            spawnedSlots.Add(slot);
        }
    }
}
