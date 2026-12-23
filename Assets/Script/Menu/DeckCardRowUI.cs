using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Fila individual de una carta agrupada con su cantidad dentro del visor de mazo.
/// </summary>
public class DeckCardRowUI : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Image elementStripeImage;
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private TextMeshProUGUI costText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private TextMeshProUGUI metaText;
    [SerializeField] private TextMeshProUGUI countText;

    private CardSO boundCard;
    private int boundCount;
    private Action<CardSO, int, DeckCardRowUI> onSelected;
    private bool isSelected;

    public void Bind(CardSO card, int copyCount, Action<CardSO, int, DeckCardRowUI> selectionCallback)
    {
        boundCard = card;
        boundCount = copyCount;
        onSelected = selectionCallback;

        if (card == null)
            return;

        if (thumbnailImage != null)
        {
            thumbnailImage.sprite = card.image;
            thumbnailImage.preserveAspect = true;
        }

        if (costText != null)
            costText.text = card.cost.ToString();

        if (nameText != null)
            nameText.text = string.IsNullOrEmpty(card.cardName) ? card.name : card.cardName;

        if (metaText != null)
            metaText.text = $"{GetCardTypeLabel(card.type)}  •  {GetElementLabel(card.elements)}";

        if (countText != null)
            countText.text = $"x{copyCount}";

        if (elementStripeImage != null)
            elementStripeImage.color = GetElementColor(card.elements);

        SetSelected(false);
    }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (backgroundImage != null)
        {
            backgroundImage.color = isSelected
                ? new Color(0.24f, 0.19f, 0.14f, 0.96f)
                : new Color(0.11f, 0.10f, 0.13f, 0.90f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        onSelected?.Invoke(boundCard, boundCount, this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        onSelected?.Invoke(boundCard, boundCount, this);
    }

    private static string GetCardTypeLabel(CardType type)
    {
        switch (type)
        {
            case CardType.Unit: return "Invocación";
            case CardType.Tactic: return "Táctica";
            default: return "Habilidad";
        }
    }

    private static string GetElementLabel(Element element)
    {
        switch (element)
        {
            case Element.Fire: return "Fuego";
            case Element.Water: return "Agua";
            case Element.Earth: return "Tierra";
            case Element.Air: return "Aire";
            case Element.Thunder: return "Trueno";
            case Element.All: return "Todos";
            default: return "Neutral";
        }
    }

    private static Color GetElementColor(Element element)
    {
        switch (element)
        {
            case Element.Fire: return new Color(0.92f, 0.36f, 0.24f, 1f);
            case Element.Water: return new Color(0.28f, 0.64f, 0.96f, 1f);
            case Element.Earth: return new Color(0.80f, 0.62f, 0.30f, 1f);
            case Element.Air: return new Color(0.36f, 0.84f, 0.76f, 1f);
            case Element.Thunder: return new Color(0.76f, 0.56f, 1f, 1f);
            case Element.All: return new Color(0.94f, 0.78f, 0.38f, 1f);
            default: return new Color(0.66f, 0.64f, 0.68f, 1f);
        }
    }
}
