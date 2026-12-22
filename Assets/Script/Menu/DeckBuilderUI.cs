using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Creador de mazos visual con mini-cartas y separación entre Unidades y Cartas.
/// </summary>
public class DeckBuilderUI : MonoBehaviour
{
    [Header("Paneles y botones")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private Transform catalogContainer;
    [SerializeField] private Transform deckContainer;
    [SerializeField] private TextMeshProUGUI countLabel;
    [SerializeField] private Button saveAndUseButton;
    [SerializeField] private Button closeButton;

    [Header("Filtros Catálogo")]
    [SerializeField] private Button cardsTabButton;
    [SerializeField] private Button unitsTabButton;

    [Header("Vista previa carta tocada")]
    [SerializeField] private CardUI touchedCardPreview;

    private readonly List<CardSO> currentDeck = new List<CardSO>();
    private readonly List<GameObject> spawnedCatalog = new List<GameObject>();
    private readonly List<GameObject> spawnedDeck = new List<GameObject>();
    private CardSO[] allCards;
    private bool showUnitsOnly = false;

    private void Awake()
    {
        allCards = Resources.LoadAll<CardSO>("Cards");

        if (saveAndUseButton != null)
            saveAndUseButton.onClick.AddListener(SaveAndClose);

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (cardsTabButton != null)
            cardsTabButton.onClick.AddListener(() => SetFilter(false));

        if (unitsTabButton != null)
            unitsTabButton.onClick.AddListener(() => SetFilter(true));

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void Open()
    {
        if (allCards == null || allCards.Length == 0)
            allCards = Resources.LoadAll<CardSO>("Cards");

        currentDeck.Clear();
        if (CustomDeckService.HasCustomDeck)
        {
            currentDeck.AddRange(CustomDeckService.LoadCustomDeck());
        }
        else
        {
            currentDeck.AddRange(PlayerCollectionService.GetUnlockedCards());
            if (allCards != null)
            {
                for (int i = 0; i < allCards.Length && currentDeck.Count < DeckRules.MinDeckSize; i++)
                {
                    CardSO c = allCards[i];
                    if (c == null || c.effectType == EffectType.SpawnUnit) continue;
                    while (CountCopies(c) < DeckRules.MaxCopiesPerCard && currentDeck.Count < DeckRules.MinDeckSize)
                        currentDeck.Add(c);
                }
            }
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);

        ClearPreview();
        RefreshAll();
    }

    public void Close()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void SetFilter(bool unitsOnly)
    {
        showUnitsOnly = unitsOnly;
        AudioManager.Play(AudioManager.SfxType.Hover, 0.6f);
        RefreshAll();
    }

    private void SaveAndClose()
    {
        if (currentDeck.Count < DeckRules.MinDeckSize)
        {
            AudioManager.Play(AudioManager.SfxType.Error, 0.7f);
            if (countLabel != null)
                countLabel.text = $"Mínimo {DeckRules.MinDeckSize} cartas ({currentDeck.Count}/{DeckRules.MaxDeckSize})";
            return;
        }

        AudioManager.Play(AudioManager.SfxType.CardPlay, 0.85f);
        CustomDeckService.SaveCustomDeck(currentDeck);
        Close();
    }

    private void RefreshAll()
    {
        ClearList(spawnedCatalog);
        ClearList(spawnedDeck);

        if (countLabel != null)
            countLabel.text = $"Mazo: {currentDeck.Count} / {DeckRules.MaxDeckSize} cartas (mín. {DeckRules.MinDeckSize})";

        if (catalogContainer != null && allCards != null)
        {
            for (int i = 0; i < allCards.Length; i++)
            {
                CardSO c = allCards[i];
                if (c == null) continue;
                bool isUnit = c.effectType == EffectType.SpawnUnit;
                if (isUnit != showUnitsOnly) continue;

                int copies = CountCopies(c);
                GameObject tile = CreateMiniCard(c, $"{copies}/{DeckRules.MaxCopiesPerCard}", () => TryAddCard(c));
                tile.transform.SetParent(catalogContainer, false);
                spawnedCatalog.Add(tile);
            }
        }

        if (deckContainer != null)
        {
            var seen = new HashSet<CardSO>();
            for (int i = 0; i < currentDeck.Count; i++)
            {
                CardSO c = currentDeck[i];
                if (c == null || !seen.Add(c)) continue;
                int copies = CountCopies(c);
                GameObject tile = CreateMiniCard(c, $"x{copies}", () => RemoveCard(c));
                tile.transform.SetParent(deckContainer, false);
                spawnedDeck.Add(tile);
            }
        }
    }

    private void ShowPreview(CardSO card)
    {
        if (touchedCardPreview == null || card == null)
            return;

        touchedCardPreview.gameObject.SetActive(true);
        touchedCardPreview.LoadCard(card);
    }

    private void ClearPreview()
    {
        if (touchedCardPreview == null)
            return;

        touchedCardPreview.gameObject.SetActive(false);
    }

    private void TryAddCard(CardSO card)
    {
        ShowPreview(card);
        if (card == null || currentDeck.Count >= DeckRules.MaxDeckSize) return;
        if (CountCopies(card) >= DeckRules.MaxCopiesPerCard)
        {
            AudioManager.Play(AudioManager.SfxType.Error, 0.6f);
            return;
        }

        AudioManager.Play(AudioManager.SfxType.Hover, 0.6f);
        currentDeck.Add(card);
        RefreshAll();
    }

    private void RemoveCard(CardSO card)
    {
        ShowPreview(card);
        if (card == null) return;
        int idx = currentDeck.IndexOf(card);
        if (idx >= 0)
        {
            currentDeck.RemoveAt(idx);
            AudioManager.Play(AudioManager.SfxType.Hover, 0.5f);
            RefreshAll();
        }
    }

    private int CountCopies(CardSO card)
    {
        int count = 0;
        for (int i = 0; i < currentDeck.Count; i++)
            if (currentDeck[i] == card) count++;
        return count;
    }

    private static void ClearList(List<GameObject> list)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i] != null) Destroy(list[i]);
        list.Clear();
    }

    private static GameObject CreateMiniCard(CardSO card, string badge, System.Action onClick)
    {
        var go = new GameObject($"MiniCard_{card.cardName}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(114f, 152f);
        go.GetComponent<Image>().color = new Color(0.11f, 0.11f, 0.16f, 0.96f);
        go.GetComponent<Outline>().effectColor = new Color(0.76f, 0.62f, 0.32f, 0.85f);

        // Arte
        var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image));
        artGo.transform.SetParent(go.transform, false);
        var aRt = artGo.GetComponent<RectTransform>();
        aRt.anchorMin = new Vector2(0f, 1f);
        aRt.anchorMax = new Vector2(1f, 1f);
        aRt.pivot = new Vector2(0.5f, 1f);
        aRt.offsetMin = new Vector2(6f, -94f);
        aRt.offsetMax = new Vector2(-6f, -6f);
        var aImg = artGo.GetComponent<Image>();
        aImg.sprite = card.image;
        aImg.preserveAspect = true;
        aImg.color = card.image != null ? Color.white : new Color(0.25f, 0.25f, 0.3f, 1f);

        // Costo arriba-izquierda
        var costGo = new GameObject("Cost", typeof(RectTransform), typeof(Image));
        costGo.transform.SetParent(go.transform, false);
        var cRt = costGo.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0f, 1f);
        cRt.anchorMax = new Vector2(0f, 1f);
        cRt.pivot = new Vector2(0f, 1f);
        cRt.anchoredPosition = new Vector2(4f, -4f);
        cRt.sizeDelta = new Vector2(26f, 26f);
        costGo.GetComponent<Image>().color = new Color(0.12f, 0.32f, 0.56f, 0.95f);

        var cTxt = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        cTxt.transform.SetParent(costGo.transform, false);
        var ctRt = cTxt.GetComponent<RectTransform>();
        ctRt.anchorMin = Vector2.zero;
        ctRt.anchorMax = Vector2.one;
        ctRt.offsetMin = Vector2.zero;
        ctRt.offsetMax = Vector2.zero;
        var cTmp = cTxt.GetComponent<TextMeshProUGUI>();
        cTmp.text = card.cost.ToString();
        cTmp.fontSize = 14f;
        cTmp.color = Color.white;
        cTmp.alignment = TextAlignmentOptions.Center;

        // Badge copias arriba-derecha
        var bGo = new GameObject("Badge", typeof(RectTransform), typeof(Image));
        bGo.transform.SetParent(go.transform, false);
        var bRt = bGo.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(1f, 1f);
        bRt.anchorMax = new Vector2(1f, 1f);
        bRt.pivot = new Vector2(1f, 1f);
        bRt.anchoredPosition = new Vector2(-4f, -4f);
        bRt.sizeDelta = new Vector2(40f, 24f);
        bGo.GetComponent<Image>().color = new Color(0.45f, 0.22f, 0.16f, 0.95f);

        var bTxt = new GameObject("Txt", typeof(RectTransform), typeof(TextMeshProUGUI));
        bTxt.transform.SetParent(bGo.transform, false);
        var btRt = bTxt.GetComponent<RectTransform>();
        btRt.anchorMin = Vector2.zero;
        btRt.anchorMax = Vector2.one;
        btRt.offsetMin = Vector2.zero;
        btRt.offsetMax = Vector2.zero;
        var bTmp = bTxt.GetComponent<TextMeshProUGUI>();
        bTmp.text = badge;
        bTmp.fontSize = 12f;
        bTmp.color = Color.white;
        bTmp.alignment = TextAlignmentOptions.Center;

        // Nombre abajo
        var nGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
        nGo.transform.SetParent(go.transform, false);
        var nRt = nGo.GetComponent<RectTransform>();
        nRt.anchorMin = Vector2.zero;
        nRt.anchorMax = new Vector2(1f, 0f);
        nRt.pivot = new Vector2(0.5f, 0f);
        nRt.offsetMin = new Vector2(6f, 4f);
        nRt.offsetMax = new Vector2(-6f, 54f);
        var nTmp = nGo.GetComponent<TextMeshProUGUI>();
        nTmp.text = card.cardName;
        nTmp.fontSize = 12f;
        nTmp.enableAutoSizing = true;
        nTmp.fontSizeMin = 9f;
        nTmp.fontSizeMax = 12f;
        nTmp.color = new Color(0.96f, 0.94f, 0.86f, 1f);
        nTmp.alignment = TextAlignmentOptions.Center;

        go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        return go;
    }
}
