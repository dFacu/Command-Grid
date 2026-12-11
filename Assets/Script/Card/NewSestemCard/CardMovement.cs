using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardMovement : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly List<CardMovement> AllCards = new List<CardMovement>();
    public static CardMovement ActiveTeleportCard { get; private set; }
    public static bool IsTeleportSelectingDestination => ActiveTeleportCard != null;

    private RectTransform rectTransform;
    private Canvas canvas;
    private RectTransform canvasRectTranform;
    private Vector3 originalScale;
    private int currentState = 0;
    private Quaternion originalRotation;
    private Vector3 originalPosition;

    [SerializeField] private float selectScale = 1.92f;
    [SerializeField] private float hoverLiftY = 192f;
    [SerializeField] private Vector2 cardPlay;
    [SerializeField] private Vector3 playPosition;
    [SerializeField] private GameObject glowEffect;
    [SerializeField] private GameObject playArrow;
    [SerializeField] private float lerpFactor = 0.1f;
    [SerializeField] private int cardPlayDivider = 4;
    [SerializeField] private float cardPlayMultiplier = 1f;
    [SerializeField] private bool needUpdateCardPlayPosition = false;
    [SerializeField] private int playPositionYDivider = 2;
    [SerializeField] private float playPositionYMultiplier = 1f;
    [SerializeField] private int playPositionXDivider = 4;
    [SerializeField] private float playPositionXMultiplier = 1f;
    [SerializeField] private bool needUpdatePlayPosition = false;

    [SerializeField] private GridControler gridManager;

    private Unit teleportTarget;
    private bool isTouchInspectActive;
    private bool draggedSincePress;
    private Vector2 pressScreenPos;

    void Awake()
    {
        if (!AllCards.Contains(this))
            AllCards.Add(this);

        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();

        if (canvas != null)
        {
            canvasRectTranform = canvas.GetComponent<RectTransform>();
        }

        originalScale = rectTransform.localScale;
        originalPosition = rectTransform.localPosition;
        originalRotation = rectTransform.localRotation;

        updateCardPlayPostion();
        updatePlayPostion();

        gridManager = FindAnyObjectByType<GridControler>();
    }

    private void OnDestroy()
    {
        AllCards.Remove(this);
        if (ActiveTeleportCard == this)
            ActiveTeleportCard = null;
    }

    public static void CancelActiveTeleport()
    {
        if (ActiveTeleportCard == null)
            return;

        CardMovement card = ActiveTeleportCard;
        card.teleportTarget = null;
        ActiveTeleportCard = null;
        CombatToastUI.Show("Teletransporte cancelado.", false);
        card.TransitionToState0();
    }

    private static void ClearOtherTouchInspected(CardMovement except)
    {
        for (int i = AllCards.Count - 1; i >= 0; i--)
        {
            CardMovement other = AllCards[i];
            if (other != null && other != except && other.currentState == 1 && other.isTouchInspectActive)
            {
                other.TransitionToState0();
            }
        }
    }

    private static bool IsTouchPointer(PointerEventData eventData)
    {
        return Input.touchCount > 0 || (eventData != null && eventData.pointerId >= 0);
    }

    private Vector2 GetPointerScreenPos()
    {
        if (Input.touchCount > 0)
            return Input.GetTouch(0).position;

        return Input.mousePosition;
    }

    private float GetNormalizedPlayThresholdY()
    {
        float ratio = cardPlayDivider != 0 ? (cardPlayMultiplier / cardPlayDivider) : 0.25f;
        return Screen.height * Mathf.Clamp(ratio, 0.1f, 0.6f);
    }

    private bool IsPointerDownNow()
    {
        return Input.GetMouseButton(0) || Input.touchCount > 0;
    }

    private bool CanInteractWithCards()
    {
        return TurnManager.Instance == null ||
               (!TurnManager.Instance.IsGameOver &&
                !TurnManager.Instance.IsPaused &&
                TurnManager.Instance.currentTurn == TurnManager.TurnState.PlayerTurn);
    }

    void Update()
    {
        if (needUpdateCardPlayPosition)
        {
            updateCardPlayPostion();
        }

        if (needUpdatePlayPosition)
        {
            updatePlayPostion();
        }

        if (currentState != 0 && !CanInteractWithCards())
        {
            teleportTarget = null;
            TransitionToState0();
            return;
        }

        // En táctil, cerrar la vista ampliada si se toca fuera de la carta
        if (currentState == 1 && isTouchInspectActive && Input.GetMouseButtonDown(0))
        {
            if (!RectTransformUtility.RectangleContainsScreenPoint(rectTransform, GetPointerScreenPos(),
                canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null))
            {
                TransitionToState0();
                return;
            }
        }

        switch (currentState)
        {
            case 1:
                HandleHoverState();
                break;
            case 2:
                HandleDragState();
                if (!IsPointerDownNow())
                {
                    TransitionToState0();
                }
                break;
            case 3:
                HandlePlayState();
                break;
            case 4:
                HandleTeleportDestinationState();
                break;
        }
    }

    private void TransitionToState0()
    {
        currentState = 0;
        isTouchInspectActive = false;
        if (ActiveTeleportCard == this)
            ActiveTeleportCard = null;

        rectTransform.localScale = originalScale;
        rectTransform.localRotation = originalRotation;
        rectTransform.localPosition = originalPosition;

        if (glowEffect != null)
            glowEffect.SetActive(false);

        if (playArrow != null)
            playArrow.SetActive(false);

        GridCellHighlighter.ClearCardPreview();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!CanInteractWithCards() || IsTouchPointer(eventData))
            return;

        if (currentState == 0)
        {
            CaptureRestPose();
            transform.SetAsLastSibling();
            AudioManager.Play(AudioManager.SfxType.Hover, 0.45f);
            currentState = 1;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (IsTouchPointer(eventData) || isTouchInspectActive)
            return;

        if (currentState == 1)
        {
            TransitionToState0();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanInteractWithCards())
            return;

        draggedSincePress = false;
        pressScreenPos = eventData != null ? eventData.position : GetPointerScreenPos();

        bool isTouch = IsTouchPointer(eventData);

        if (currentState == 0)
        {
            CaptureRestPose();
            transform.SetAsLastSibling();
            AudioManager.Play(AudioManager.SfxType.Hover, 0.45f);
            currentState = 1;
            isTouchInspectActive = isTouch;
            if (isTouch)
                ClearOtherTouchInspected(this);
        }

        CardUI card = GetComponent<CardUI>();
        NotifyWhyCardCantPlay(card);

        // En mouse de escritorio pasar directo al estado de arrastre; en táctil esperar a que deslice o toque de nuevo.
        if (!isTouch && currentState == 1)
        {
            currentState = 2;
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!CanInteractWithCards())
            return;

        // En táctil: primer toque deja la carta ampliada para leer; segundo toque sin arrastrar la guarda.
        if (IsTouchPointer(eventData) && currentState == 1 && !draggedSincePress)
        {
            isTouchInspectActive = true;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanInteractWithCards())
            return;

        Vector2 currentPos = eventData != null ? eventData.position : GetPointerScreenPos();
        if (Vector2.Distance(pressScreenPos, currentPos) > 10f)
        {
            draggedSincePress = true;
            if (currentState == 1)
            {
                isTouchInspectActive = false;
                currentState = 2;
            }
        }

        if (currentState == 2)
        {
            CardUI card = GetComponent<CardUI>();
            if (GetCurrentCardCost(card) <= Manager.Instance.player.currentPoints)
            {
                if (GetPointerScreenPos().y > GetNormalizedPlayThresholdY())
                {
                    currentState = 3;
                    if (playArrow != null)
                        playArrow.SetActive(true);
                    rectTransform.localPosition = Vector3.Lerp(rectTransform.position, playPosition, lerpFactor);
                }
            }
        }
    }

    private void CaptureRestPose()
    {
        originalPosition = rectTransform.localPosition;
        originalRotation = rectTransform.localRotation;
        originalScale = rectTransform.localScale;
    }

    private void NotifyWhyCardCantPlay(CardUI card)
    {
        if (card == null || card.cardData == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        PlayerResources player = Manager.Instance.player;
        int cost = GetCurrentCardCost(card);

        if (player.currentPoints < cost)
        {
            CombatToastUI.Show($"Puntos insuficientes ({player.currentPoints}/{cost} PC).");
            return;
        }

        bool needsSource = card.cardData.effectType != EffectType.SpawnUnit &&
                           card.cardData.effectType != EffectType.Petrify;
        if (!needsSource)
            return;

        Unit sourceUnit = player.selectedUnit;
        if (sourceUnit == null)
        {
            CombatToastUI.Show("Debés seleccionar una unidad aliada para usar esta carta.");
            return;
        }

        if (sourceUnit.isPetrified)
        {
            CombatToastUI.Show("La unidad seleccionada está petrificada y no puede usar cartas.");
            return;
        }

        if (sourceUnit.isBulwarkProtected)
        {
            CombatToastUI.Show("La unidad seleccionada está bajo Baluarte Absoluto.");
            return;
        }

        if (!sourceUnit.CanUseCardElement(card.cardData))
        {
            CombatToastUI.Show($"La unidad seleccionada no domina el elemento ({card.cardData.elements}).");
        }
    }

    private void HandleHoverState()
    {
        CardUI card = GetComponent<CardUI>();
        bool canAfford = GetCurrentCardCost(card) <= Manager.Instance.player.currentPoints;
        bool elementOk = card == null || card.IsElementPlayableForSelectedUnit();

        if (glowEffect != null)
            glowEffect.SetActive(canAfford && elementOk);

        rectTransform.localScale = originalScale * selectScale;
        rectTransform.localRotation = Quaternion.identity;
        rectTransform.localPosition = originalPosition + new Vector3(0f, hoverLiftY, 0f);
    }

    private void HandleDragState()
    {
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, originalScale, lerpFactor * 1.6f);

        CardUI card = GetComponent<CardUI>();
        if (GetCurrentCardCost(card) <= Manager.Instance.player.currentPoints)
        {
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.position = Vector3.Lerp(rectTransform.position, GetPointerScreenPos(), lerpFactor);
        }
    }

    private void HandlePlayState()
    {
        rectTransform.localScale = originalScale;
        rectTransform.localPosition = playPosition;
        rectTransform.localRotation = Quaternion.identity;

        CardUI previewUI = GetComponent<CardUI>();
        CardSO previewCard = previewUI != null ? previewUI.cardData : null;
        Unit previewSource = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        TileClick hoveredTile = RaycastTileUnderCursor(out _);
        GridCellHighlighter.SetCardPreview(previewCard, previewSource, hoveredTile, null);

        if (!IsPointerDownNow())
        {
            Ray ray = Camera.main.ScreenPointToRay(GetPointerScreenPos());
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                TileClick cell = hit.collider.GetComponentInParent<TileClick>();
                Unit target = hit.collider.GetComponentInParent<Unit>();

                if (cell == null && target != null && GridControler.Instance != null)
                {
                    cell = GridControler.Instance.GetTile(target.currentCell);
                }

                CardUI c = GetComponent<CardUI>();
                CardSO card = c != null ? c.cardData : null;

                if (card != null && card.effectType == EffectType.Teleport)
                {
                    Unit sourceTp = Manager.Instance.player.selectedUnit;
                    int tpCost = sourceTp != null ? sourceTp.GetCardCost(card) : card.cost;

                    if (Manager.Instance.player.currentPoints < tpCost)
                    {
                        CombatToastUI.Show("No tenés suficientes puntos para jugar esta carta.");
                        TransitionToState0();
                        return;
                    }

                    if (!CardExecutor.Instance.CanPrepareTeleport(card, target, Manager.Instance.player, sourceTp))
                    {
                        TransitionToState0();
                        return;
                    }

                    teleportTarget = target;
                    currentState = 4;
                    ActiveTeleportCard = this;
                    if (playArrow != null)
                        playArrow.SetActive(false);

                    string cleanTarget = target.name.Replace("(Clone)", "").Trim();
                    Debug.Log($"Unidad seleccionada: {teleportTarget.name}. Ahora elegí el destino.");
                    CombatToastUI.Show($"Elegí destino para {cleanTarget}.", false);
                    GridCellHighlighter.SetCardPreview(card, previewSource, hoveredTile, teleportTarget);

                    return;
                }

                if (card != null)
                {
                    Unit sourceUnit = Manager.Instance.player.selectedUnit;
                    int finalCost = sourceUnit != null
                        ? sourceUnit.GetCardCost(card)
                        : card.cost;

                    if (Manager.Instance.player.currentPoints < finalCost)
                    {
                        Debug.Log("No tenés suficientes puntos para jugar esta carta.");
                        CombatToastUI.Show("No tenés suficientes puntos para jugar esta carta.");
                        TransitionToState0();
                        return;
                    }

                    bool ejecutada = CardExecutor.Instance.PlayExecuter(
                        card,
                        cell,
                        target,
                        Manager.Instance.player,
                        Manager.Instance.enemy,
                        sourceUnit
                    );

                    if (ejecutada)
                    {
                        CompletePlayedCard(card, sourceUnit, finalCost);
                        return;
                    }
                }
            }
            else
            {
                CombatToastUI.Show("Soltá la carta sobre una casilla o unidad válida.");
            }

            TransitionToState0();
        }

        if (GetPointerScreenPos().y < GetNormalizedPlayThresholdY())
        {
            currentState = 2;
            if (playArrow != null)
                playArrow.SetActive(false);
            GridCellHighlighter.ClearCardPreview();
        }
    }

    private void HandleTeleportDestinationState()
    {
        ActiveTeleportCard = this;
        rectTransform.localScale = Vector3.Lerp(rectTransform.localScale, originalScale * 1.15f, lerpFactor * 2f);
        rectTransform.localPosition = Vector3.Lerp(rectTransform.localPosition, originalPosition + new Vector3(0f, 60f, 0f), lerpFactor * 2f);
        rectTransform.localRotation = Quaternion.identity;

        if (glowEffect != null)
            glowEffect.SetActive(true);

        if (playArrow != null)
            playArrow.SetActive(false);

        CardUI cardUI = GetComponent<CardUI>();
        CardSO card = cardUI != null ? cardUI.cardData : null;
        Unit sourceUnit = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            CancelActiveTeleport();
            return;
        }

        TileClick hoveredTile = RaycastTileUnderCursor(out _);
        GridCellHighlighter.SetCardPreview(card, sourceUnit, hoveredTile, teleportTarget);

        bool releasedTap = Input.GetMouseButtonUp(0) ||
                           (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended);
        if (!releasedTap)
            return;

        if (IsPointerOverBlockingUI())
            return;

        TileClick destination = RaycastTileUnderCursor(out _);

        if (destination == null)
        {
            Debug.Log("Seleccioná una casilla del tablero.");
            CombatToastUI.Show("Seleccioná una casilla del tablero.");
            return;
        }

        if (card == null || teleportTarget == null || sourceUnit == null)
        {
            teleportTarget = null;
            ActiveTeleportCard = null;
            TransitionToState0();
            return;
        }

        int finalCost = sourceUnit.GetCardCost(card);

        if (Manager.Instance.player.currentPoints < finalCost)
        {
            Debug.Log("No tenés suficientes puntos para jugar esta carta.");
            CombatToastUI.Show("No tenés suficientes puntos para jugar esta carta.");
            teleportTarget = null;
            ActiveTeleportCard = null;
            TransitionToState0();
            return;
        }

        bool ejecutada = CardExecutor.Instance.PlayExecuter(
            card,
            destination,
            teleportTarget,
            Manager.Instance.player,
            Manager.Instance.enemy,
            sourceUnit
        );

        if (ejecutada)
        {
            teleportTarget = null;
            ActiveTeleportCard = null;
            CompletePlayedCard(card, sourceUnit, finalCost);
        }
        else
        {
            Debug.Log("No se pudo teletransportar. Seleccioná otro destino.");
        }
    }

    private bool IsPointerOverBlockingUI()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = GetPointerScreenPos()
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        for (int i = 0; i < results.Count; i++)
        {
            GameObject hitObj = results[i].gameObject;
            if (hitObj == null || hitObj == gameObject || hitObj.transform.IsChildOf(transform))
                continue;

            if (!(results[i].module is GraphicRaycaster))
                continue;

            // Ignorar fondos o imágenes decorativas (como FondoCanvas/Image); bloquear solo si hay UI interactiva.
            if (hitObj.GetComponentInParent<Selectable>() != null ||
                hitObj.GetComponentInParent<IPointerClickHandler>() != null ||
                hitObj.GetComponentInParent<IDragHandler>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private TileClick RaycastTileUnderCursor(out Unit hitUnit)
    {
        hitUnit = null;
        if (Camera.main == null)
            return null;

        Ray ray = Camera.main.ScreenPointToRay(GetPointerScreenPos());
        RaycastHit[] hits = Physics.RaycastAll(ray);
        if (hits == null || hits.Length == 0)
            return null;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        TileClick firstTile = null;
        Unit firstUnit = null;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null)
                continue;

            if (firstTile == null)
                firstTile = col.GetComponentInParent<TileClick>();

            if (firstUnit == null)
                firstUnit = col.GetComponentInParent<Unit>();
        }

        hitUnit = firstUnit;
        if (firstTile == null && firstUnit != null && GridControler.Instance != null)
            firstTile = GridControler.Instance.GetTile(firstUnit.currentCell);

        return firstTile;
    }

    private void CompletePlayedCard(CardSO card, Unit sourceUnit, int finalCost)
    {
        GridCellHighlighter.ClearCardPreview();
        AudioManager.Play(AudioManager.SfxType.CardPlay);
        if (ActiveTeleportCard == this)
            ActiveTeleportCard = null;

        Manager.Instance.player.SpendPoints(finalCost);

        if (sourceUnit != null)
        {
            sourceUnit.RegisterElementalCard(card);
            EffectZone.RegisterNexusCardUse(sourceUnit, card);
        }

        DiscardManager discardManager = FindAnyObjectByType<DiscardManager>();
        if (discardManager != null)
        {
            discardManager.AddToDiscard(card);
        }

        HandManager handManager = FindAnyObjectByType<HandManager>();
        if (handManager != null)
        {
            handManager.cardsInHand.Remove(gameObject);
            handManager.UpdateHandVisuals();
        }

        Debug.Log($"Carta ejecutada correctamente. Coste pagado: {finalCost}");
        string playerName = string.IsNullOrEmpty(Manager.Instance.player.ownerName)
            ? "Jugador"
            : Manager.Instance.player.ownerName;
        BattleLogUI.Log($"{playerName} jugó {card.cardName}.", BattleLogUI.LogCategory.Player);

        Destroy(gameObject);
    }

    private void updateCardPlayPostion()
    {
        if (cardPlayDivider != 0 && canvasRectTranform != null)
        {
            float segment = cardPlayMultiplier / cardPlayDivider;
            cardPlay.y = canvasRectTranform.rect.height * segment;
        }
    }

    private void updatePlayPostion()
    {
        if (canvasRectTranform != null && playPositionYDivider != 0 && playPositionXDivider != 0)
        {
            float segmentX = playPositionXMultiplier / playPositionXDivider;
            float segmentY = playPositionYMultiplier / playPositionYDivider;
            playPosition.x = canvasRectTranform.rect.width * segmentX;
            playPosition.y = canvasRectTranform.rect.height * segmentY;
        }
    }

    private int GetCurrentCardCost(CardUI card)
    {
        if (card == null || card.cardData == null || Manager.Instance == null || Manager.Instance.player == null)
            return 0;

        Unit sourceUnit = Manager.Instance.player.selectedUnit;
        return sourceUnit != null
            ? sourceUnit.GetCardCost(card.cardData)
            : card.cardData.cost;
    }
}
