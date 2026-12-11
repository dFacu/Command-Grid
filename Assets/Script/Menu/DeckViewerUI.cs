using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra el contenido completo de un mazo agrupado por carta con sus cantidades y previsualización detallada.
/// </summary>
public class DeckViewerUI : MonoBehaviour
{
    [Header("Paneles y Navegación")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Button closeButton;

    [Header("Cabecera")]
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI summaryText;
    [SerializeField] private TextMeshProUGUI breakdownText;

    [Header("Lista de Cartas")]
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform contentRoot;
    [SerializeField] private DeckCardRowUI rowPrefab;

    [Header("Previsualización de Carta")]
    [SerializeField] private CardUI previewCardUI;
    [SerializeField] private TextMeshProUGUI previewStatsText;

    private readonly List<DeckCardRowUI> spawnedRows = new List<DeckCardRowUI>();
    private DeckCardRowUI currentSelectedRow;
    private Action onClosedCallback;

    private void Awake()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (previewCardUI != null)
        {
            previewCardUI.SetPreviewMode(true);
            CardMovement cm = previewCardUI.GetComponent<CardMovement>();
            if (cm != null)
                cm.enabled = false;
        }
    }

    public void OpenPreset(DeckPresetSO preset, Action onClosed = null)
    {
        if (preset == null)
            return;

        onClosedCallback = onClosed;

        if (panelRoot != null)
            panelRoot.SetActive(true);

        PopulateDeck(preset.deckName, preset.cards);
    }

    public void OpenCombinedPresets(DeckPresetSO first, DeckPresetSO second, Action onClosed = null)
    {
        if (first == null || second == null || first == second)
            return;

        onClosedCallback = onClosed;

        if (panelRoot != null)
            panelRoot.SetActive(true);

        List<CardSO> combined = DeckRules.CombineDecks(first, second);
        PopulateDeck($"{first.deckName} + {second.deckName}", combined);
    }

    public void Close()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        onClosedCallback?.Invoke();
    }

    public void HideImmediate()
    {
        onClosedCallback = null;
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private void PopulateDeck(string deckName, List<CardSO> rawCards)
    {
        ClearRows();

        List<CardSO> cards = rawCards != null
            ? rawCards.Where(c => c != null).ToList()
            : new List<CardSO>();

        DeckRules.ValidateCounts(cards, out int total, out int units, out int maxCopies);

        int abilityCount = cards.Count(c => c.type == CardType.Ability);
        int tacticCount = cards.Count(c => c.type == CardType.Tactic);

        if (titleText != null)
            titleText.text = string.IsNullOrEmpty(deckName) ? "Detalle del Mazo" : deckName;

        if (summaryText != null)
        {
            bool sizeOk = total >= DeckRules.MinDeckSize && total <= DeckRules.MaxDeckSize;
            bool unitsOk = units <= DeckRules.MaxUnitCardsPerDeck;
            bool copiesOk = maxCopies <= DeckRules.MaxCopiesPerCard;
            string statusTag = (sizeOk && unitsOk && copiesOk) ? "Válido" : "Revisar límites";

            summaryText.text =
                $"{total} / {DeckRules.MaxDeckSize} cartas  •  Unidades: {units}/{DeckRules.MaxUnitCardsPerDeck}  •  Máx. copias: {maxCopies}/{DeckRules.MaxCopiesPerCard}  ({statusTag})";
        }

        if (breakdownText != null)
        {
            breakdownText.text = $"Invocaciones: {units}   |   Habilidades: {abilityCount}   |   Tácticas: {tacticCount}";
        }

        // Agrupar por CardSO manteniendo primero Invocaciones, luego por coste ascendente y nombre.
        var grouped = cards
            .GroupBy(c => c)
            .Select(g => new { Card = g.Key, Count = g.Count() })
            .OrderByDescending(x => DeckRules.IsUnitCard(x.Card))
            .ThenBy(x => x.Card.cost)
            .ThenBy(x => string.IsNullOrEmpty(x.Card.cardName) ? x.Card.name : x.Card.cardName)
            .ToList();

        DeckCardRowUI firstRow = null;
        CardSO firstCard = null;
        int firstCount = 0;

        if (contentRoot != null && rowPrefab != null)
        {
            foreach (var entry in grouped)
            {
                DeckCardRowUI row = Instantiate(rowPrefab, contentRoot);
                row.gameObject.SetActive(true);
                row.Bind(entry.Card, entry.Count, OnRowSelected);
                spawnedRows.Add(row);

                if (firstRow == null)
                {
                    firstRow = row;
                    firstCard = entry.Card;
                    firstCount = entry.Count;
                }
            }
        }

        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 1f;

        if (firstRow != null && firstCard != null)
            OnRowSelected(firstCard, firstCount, firstRow);
    }

    private void OnRowSelected(CardSO card, int copyCount, DeckCardRowUI row)
    {
        if (currentSelectedRow != null)
            currentSelectedRow.SetSelected(false);

        currentSelectedRow = row;
        if (currentSelectedRow != null)
            currentSelectedRow.SetSelected(true);

        if (card == null)
            return;

        if (previewCardUI != null)
        {
            previewCardUI.SetPreviewMode(true);
            previewCardUI.LoadCard(card);
        }

        if (previewStatsText != null)
        {
            string rangeText = card.distance > 0 ? $"Alcance: {card.distance}" : "Alcance: Propio/Global";
            string durText = card.duration > 0 ? $"  •  Duración: {card.duration}t" : string.Empty;
            previewStatsText.text = $"Copias en este mazo: x{copyCount}  •  {rangeText}{durText}";
        }
    }

    private void ClearRows()
    {
        currentSelectedRow = null;

        for (int i = 0; i < spawnedRows.Count; i++)
        {
            if (spawnedRows[i] != null)
                Destroy(spawnedRows[i].gameObject);
        }
        spawnedRows.Clear();

        if (contentRoot != null)
        {
            for (int i = contentRoot.childCount - 1; i >= 0; i--)
                Destroy(contentRoot.GetChild(i).gameObject);
        }
    }
}
