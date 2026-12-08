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

    [Header("Ajuste estético")]
    [SerializeField] private Image frameImage;
    [SerializeField] private AspectRatioFitter artworkAspectFitter;

    public int distance;

    public void LoadCard(CardSO card)
    {
        if (card == null)
            return;

        cardData = card;

        if (imagen != null)
        {
            imagen.sprite = card.image;
            imagen.preserveAspect = true;

            if (artworkAspectFitter == null)
                artworkAspectFitter = imagen.GetComponent<AspectRatioFitter>();

            if (artworkAspectFitter != null && card.image != null && card.image.rect.height > 0f)
            {
                float ratio = card.image.rect.width / card.image.rect.height;
                artworkAspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                artworkAspectFitter.aspectRatio = ratio;

                // En ilustraciones verticales (2:3), alinear un poco más arriba para no cortar cabezas.
                imagen.rectTransform.pivot = ratio < 0.85f
                    ? new Vector2(0.5f, 0.72f)
                    : new Vector2(0.5f, 0.5f);
            }
        }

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

        ApplyElementTheme(card.elements);
    }

    private void ApplyElementTheme(Element element)
    {
        if (frameImage == null)
        {
            Transform marcos = transform.Find("Marcos");
            if (marcos != null)
                frameImage = marcos.GetComponent<Image>();
        }

        if (frameImage == null)
            return;

        switch (element)
        {
            case Element.Fire:
                frameImage.color = new Color(1f, 0.56f, 0.36f, 1f);
                break;
            case Element.Water:
                frameImage.color = new Color(0.45f, 0.78f, 1f, 1f);
                break;
            case Element.Earth:
                frameImage.color = new Color(0.84f, 0.70f, 0.44f, 1f);
                break;
            case Element.Air:
                frameImage.color = new Color(0.64f, 0.92f, 0.86f, 1f);
                break;
            case Element.All:
                frameImage.color = new Color(0.94f, 0.79f, 0.48f, 1f);
                break;
            default:
                frameImage.color = new Color(0.82f, 0.76f, 0.68f, 1f);
                break;
        }
    }
}
