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
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private bool trackLivePlayerState = true;

    public int distance;

    private Color defaultCostColor = Color.white;
    private Color baseElementFrameColor = new Color(0.82f, 0.76f, 0.68f, 1f);
    private bool colorInitialized;

    private int lastDisplayedCost = -999;
    private bool lastCanAfford = true;
    private bool lastElementValid = true;
    private bool hasPlayabilitySnapshot;

    private void Awake()
    {
        EnsureVisualRefs();
    }

    private void Update()
    {
        if (!trackLivePlayerState || cardData == null)
            return;

        RefreshPlayability(false);
    }

    public void SetPreviewMode(bool isPreview)
    {
        trackLivePlayerState = !isPreview;
        EnsureVisualRefs();

        if (isPreview && cardData != null)
        {
            if (costText != null)
            {
                costText.text = cardData.cost.ToString();
                costText.color = defaultCostColor;
            }

            if (canvasGroup != null)
                canvasGroup.alpha = 1f;

            if (frameImage != null)
                frameImage.color = baseElementFrameColor;
        }
    }

    public void LoadCard(CardSO card)
    {
        if (card == null)
            return;

        EnsureVisualRefs();
        cardData = card;
        hasPlayabilitySnapshot = false;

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

        if (trackLivePlayerState)
            RefreshPlayability(true);
    }

    public void RefreshPlayability(bool force = false)
    {
        if (cardData == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        PlayerResources player = Manager.Instance.player;
        Unit sourceUnit = player.selectedUnit;

        int finalCost = sourceUnit != null
            ? sourceUnit.GetCardCost(cardData)
            : cardData.cost;

        bool canAfford = player.currentPoints >= finalCost;
        bool elementValid = !RequiresSourceUnit(cardData.effectType) ||
                            (sourceUnit != null && sourceUnit.CanAct() && sourceUnit.CanUseCardElement(cardData));

        if (!force && hasPlayabilitySnapshot &&
            lastDisplayedCost == finalCost &&
            lastCanAfford == canAfford &&
            lastElementValid == elementValid)
        {
            return;
        }

        hasPlayabilitySnapshot = true;
        lastDisplayedCost = finalCost;
        lastCanAfford = canAfford;
        lastElementValid = elementValid;
        cost = finalCost;

        if (costText != null)
        {
            costText.text = finalCost.ToString();

            if (!canAfford)
                costText.color = new Color(1f, 0.36f, 0.36f, 1f);
            else if (finalCost < cardData.cost)
                costText.color = new Color(0.38f, 0.96f, 0.54f, 1f);
            else
                costText.color = defaultCostColor;
        }

        bool playable = canAfford && elementValid;

        if (canvasGroup != null)
            canvasGroup.alpha = playable ? 1f : 0.66f;

        if (frameImage != null)
        {
            frameImage.color = playable
                ? baseElementFrameColor
                : new Color(
                    baseElementFrameColor.r * 0.65f,
                    baseElementFrameColor.g * 0.65f,
                    baseElementFrameColor.b * 0.65f,
                    1f
                );
        }
    }

    public bool IsElementPlayableForSelectedUnit()
    {
        if (cardData == null)
            return false;

        if (!RequiresSourceUnit(cardData.effectType))
            return true;

        Unit sourceUnit = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        return sourceUnit != null && sourceUnit.CanAct() && sourceUnit.CanUseCardElement(cardData);
    }

    private static bool RequiresSourceUnit(EffectType effect)
    {
        return effect != EffectType.SpawnUnit && effect != EffectType.Petrify;
    }

    private void EnsureVisualRefs()
    {
        if (!colorInitialized)
        {
            if (costText != null)
                defaultCostColor = costText.color;

            colorInitialized = true;
        }

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    private void ApplyElementTheme(Element element)
    {
        if (frameImage == null)
        {
            Transform marcos = transform.Find("Marcos");
            if (marcos != null)
                frameImage = marcos.GetComponent<Image>();
        }

        switch (element)
        {
            case Element.Fire:
                baseElementFrameColor = new Color(1f, 0.56f, 0.36f, 1f);
                break;
            case Element.Water:
                baseElementFrameColor = new Color(0.45f, 0.78f, 1f, 1f);
                break;
            case Element.Earth:
                baseElementFrameColor = new Color(0.84f, 0.70f, 0.44f, 1f);
                break;
            case Element.Air:
                baseElementFrameColor = new Color(0.64f, 0.92f, 0.86f, 1f);
                break;
            case Element.Thunder:
                baseElementFrameColor = new Color(0.76f, 0.56f, 1f, 1f);
                break;
            case Element.All:
                baseElementFrameColor = new Color(0.94f, 0.79f, 0.48f, 1f);
                break;
            default:
                baseElementFrameColor = new Color(0.82f, 0.76f, 0.68f, 1f);
                break;
        }

        if (frameImage != null)
            frameImage.color = baseElementFrameColor;
    }
}
