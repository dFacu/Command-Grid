using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra las unidades invocadas debajo del HUD del Comandante y permite seleccionarlas con un toque.
/// </summary>
public class SummonedUnitsBarUI : MonoBehaviour
{
    [SerializeField] private Transform slotsContainer;

    private readonly List<GameObject> spawnedSlots = new List<GameObject>();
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
        if (slotsContainer == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
                Destroy(spawnedSlots[i]);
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

            bool isSelected = player.selectedUnit == u;
            GameObject slot = CreateUnitButton(u, isSelected);
            slot.transform.SetParent(slotsContainer, false);
            spawnedSlots.Add(slot);
        }
    }

    private GameObject CreateUnitButton(Unit unit, bool isSelected)
    {
        string cleanName = unit.gameObject.name.Replace("(Clone)", string.Empty).Trim();
        var go = new GameObject($"UnitSlot_{cleanName}", typeof(RectTransform), typeof(Image), typeof(Button));
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 44f);

        var img = go.GetComponent<Image>();
        img.color = isSelected
            ? new Color(0.18f, 0.42f, 0.24f, 0.96f)
            : new Color(0.10f, 0.11f, 0.16f, 0.90f);

        var outline = go.AddComponent<Outline>();
        outline.effectColor = isSelected
            ? new Color(0.45f, 0.96f, 0.55f, 1f)
            : new Color(0.70f, 0.58f, 0.30f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(8f, 2f);
        txtRt.offsetMax = new Vector2(-8f, -2f);

        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        string shieldTxt = unit.shield > 0 ? $" (+{unit.shield})" : string.Empty;
        tmp.text = $"{cleanName}  {unit.health} HP{shieldTxt}";
        tmp.fontSize = 14f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 10f;
        tmp.fontSizeMax = 14f;
        tmp.color = new Color(0.96f, 0.94f, 0.86f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;

        Unit targetUnit = unit;
        go.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (Manager.Instance != null && Manager.Instance.player != null)
            {
                Manager.Instance.player.SelectUnit(targetUnit);
                Refresh();
            }
        });

        return go;
    }
}
