using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI compacta para abrir la Reserva de Unidades y seleccionar cuál invocar.
/// </summary>
public class UnitReserveUI : MonoBehaviour
{
    [Header("Referencias UI")]
    [SerializeField] private Button toggleButton;
    [SerializeField] private TextMeshProUGUI toggleButtonLabel;
    [SerializeField] private GameObject listPanel;
    [SerializeField] private Transform slotsContainer;

    private readonly List<GameObject> spawnedSlots = new List<GameObject>();
    private bool isOpen;

    private void Awake()
    {
        if (toggleButton != null)
            toggleButton.onClick.AddListener(ToggleList);

        if (listPanel != null)
            listPanel.SetActive(false);
    }

    private void Start()
    {
        if (UnitReserveController.Instance != null)
            UnitReserveController.Instance.OnReserveChanged += Refresh;

        Refresh();
    }

    private void OnDestroy()
    {
        if (UnitReserveController.Instance != null)
            UnitReserveController.Instance.OnReserveChanged -= Refresh;
    }

    public void ToggleList()
    {
        isOpen = !isOpen;
        if (listPanel != null)
            listPanel.SetActive(isOpen);

        Refresh();
    }

    public void Refresh()
    {
        var ctrl = UnitReserveController.Instance;
        int count = ctrl != null ? ctrl.ReservedUnits.Count : 0;

        if (toggleButtonLabel != null)
            toggleButtonLabel.text = $"Unidades ({count})";

        if (slotsContainer == null || ctrl == null)
            return;

        for (int i = 0; i < spawnedSlots.Count; i++)
        {
            if (spawnedSlots[i] != null)
                Destroy(spawnedSlots[i]);
        }
        spawnedSlots.Clear();

        if (!isOpen)
            return;

        for (int i = 0; i < ctrl.ReservedUnits.Count; i++)
        {
            CardSO unitCard = ctrl.ReservedUnits[i];
            if (unitCard == null) continue;

            GameObject slot = CreateSlotButton(unitCard, ctrl.SelectedCard == unitCard);
            slot.transform.SetParent(slotsContainer, false);
            spawnedSlots.Add(slot);
        }
    }

    private GameObject CreateSlotButton(CardSO card, bool isSelected)
    {
        var go = new GameObject($"ReserveSlot_{card.cardName}", typeof(RectTransform), typeof(Image), typeof(Button));
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(180f, 52f);

        var img = go.GetComponent<Image>();
        img.color = isSelected
            ? new Color(0.55f, 0.36f, 0.14f, 0.96f)
            : new Color(0.12f, 0.13f, 0.18f, 0.94f);

        var outline = go.AddComponent<Outline>();
        outline.effectColor = isSelected
            ? new Color(0.98f, 0.84f, 0.40f, 1f)
            : new Color(0.65f, 0.54f, 0.30f, 0.75f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(10f, 4f);
        txtRt.offsetMax = new Vector2(-10f, -4f);

        var tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = $"{card.cardName} ({card.cost} PC)";
        tmp.fontSize = 16f;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 11f;
        tmp.fontSizeMax = 16f;
        tmp.color = new Color(0.96f, 0.93f, 0.85f, 1f);
        tmp.alignment = TextAlignmentOptions.Center;

        CardSO captured = card;
        go.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (UnitReserveController.Instance != null)
                UnitReserveController.Instance.BeginSpawnSelection(captured);
        });

        return go;
    }
}
