using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardUI : MonoBehaviour
{
    public new string name;
    public CardSO cardData;
    public TextMeshProUGUI nameText;

    public string description;
    public TextMeshProUGUI descriptionText;

    public int cost;
    public TextMeshProUGUI costText;

    public GameObject powerPanel;
    public int value;
    public TextMeshProUGUI valueText;

    public GameObject healPanel;
    public int valueH;
    public TextMeshProUGUI valueHText;

    public CardType type;

    public Element elements;

    public EffectType effectType;

    public GameObject Prefab;

    public Image imagen;

    public int distance;

    public void LoadCard(CardSO card)
    {
        if (card == null)
            return;

        cardData = card;

        if (imagen != null)
            imagen.sprite = card.image;

        Prefab = card.prefab;

        name = string.IsNullOrEmpty(card.cardName) ? card.name : card.cardName;
        if (nameText != null)
            nameText.text = name;

        description = card.description;
        if (descriptionText != null)
            descriptionText.text = description ?? string.Empty;

        cost = card.cost;
        if (costText != null)
            costText.text = cost.ToString();

        bool isHealCard = card.effectType == EffectType.Heal;
        value = isHealCard ? 0 : card.value;
        valueH = isHealCard ? card.value : 0;

        if (powerPanel != null)
        {
            powerPanel.SetActive(value > 0);
            if (value > 0 && valueText != null)
                valueText.text = value.ToString();
        }

        if (healPanel != null)
        {
            healPanel.SetActive(valueH > 0);
            if (valueH > 0 && valueHText != null)
                valueHText.text = valueH.ToString();
        }

        type = card.type;
        elements = card.elements;
        effectType = card.effectType;
        distance = card.distance;
    }
}
