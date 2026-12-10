using UnityEngine;
using UnityEngine.EventSystems;

public class CardMovement : MonoBehaviour, IDragHandler, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform rectTransform;
    private Canvas canvas;
    private RectTransform canvasRectTranform;
    private Vector3 originalScale;
    private int currentState = 0;
    private Quaternion originalRotation;
    private Vector3 originalPosition;

    [SerializeField] private float selectScale = 1.52f;
    [SerializeField] private float hoverLiftY = 78f;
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

    void Awake()
    {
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

        switch (currentState)
        {
            case 1:
                HandleHoverState();
                break;
            case 2:
                HandleDragState();
                if (!Input.GetMouseButton(0)) //Check if mouse button is released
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

        rectTransform.localScale = originalScale; //Reset Scale
        rectTransform.localRotation = originalRotation; //Reset Rotation
        rectTransform.localPosition = originalPosition; //Reset Position

        if (glowEffect != null)
            glowEffect.SetActive(false); //Disable glow effect

        if (playArrow != null)
            playArrow.SetActive(false); //Disable playArrow

        GridCellHighlighter.ClearCardPreview();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!CanInteractWithCards())
            return;

        if (currentState == 0)
        {
            originalPosition = rectTransform.localPosition;
            originalRotation = rectTransform.localRotation;
            originalScale = rectTransform.localScale;
            transform.SetAsLastSibling();

            currentState = 1;
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (currentState == 1)
        {
            TransitionToState0();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanInteractWithCards())
            return;

        if (currentState == 1)
        {
            CardUI card = GetComponent<CardUI>();
            int cost = GetCurrentCardCost(card);
            if (Manager.Instance != null && Manager.Instance.player != null &&
                Manager.Instance.player.currentPoints < cost)
            {
                CombatToastUI.Show($"Puntos insuficientes ({Manager.Instance.player.currentPoints}/{cost} PC).");
            }

            currentState = 2;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!CanInteractWithCards())
            return;

        if (currentState == 2)
        {
            CardUI card = GetComponent<CardUI>();

            if (GetCurrentCardCost(card) <= Manager.Instance.player.currentPoints)
            {
                if (Input.mousePosition.y > cardPlay.y)
                {
                    currentState = 3;
                    if (playArrow != null)
                        playArrow.SetActive(true);
                    rectTransform.localPosition = Vector3.Lerp(rectTransform.position, playPosition, lerpFactor);
                }
            }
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
        CardUI card = GetComponent<CardUI>();

        if (GetCurrentCardCost(card) <= Manager.Instance.player.currentPoints)
        {
            //Set the card's rotation to zero
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.position = Vector3.Lerp(rectTransform.position, Input.mousePosition, lerpFactor);
        }
    }

    private void HandlePlayState()
    {
        rectTransform.localPosition = playPosition;
        rectTransform.localRotation = Quaternion.identity;

        CardUI previewUI = GetComponent<CardUI>();
        CardSO previewCard = previewUI != null ? previewUI.cardData : null;
        Unit previewSource = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        TileClick hoveredTile = RaycastTileUnderCursor(out Unit hoveredUnit);
        GridCellHighlighter.SetCardPreview(previewCard, previewSource, hoveredTile, null);

        if (!Input.GetMouseButton(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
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
                    if (target == null)
                    {
                        Debug.Log("Primero seleccioná la unidad que querés teletransportar.");
                        CombatToastUI.Show("Primero seleccioná la unidad que querés teletransportar.");
                        TransitionToState0();
                        return;
                    }

                    teleportTarget = target;
                    currentState = 4;

                    string cleanTarget = target.name.Replace("(Clone)", "").Trim();
                    Debug.Log($"Unidad seleccionada: {teleportTarget.name}. Ahora elegí el destino.");
                    CombatToastUI.Show($"Elegí destino para {cleanTarget} (clic derecho cancela).", false);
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

        if (Input.mousePosition.y < cardPlay.y)
        {
            currentState = 2;
            if (playArrow != null)
                playArrow.SetActive(false);
            GridCellHighlighter.ClearCardPreview();
        }
    }

    private void HandleTeleportDestinationState()
    {
        CardUI cardUI = GetComponent<CardUI>();
        CardSO card = cardUI != null ? cardUI.cardData : null;
        Unit sourceUnit = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        // Permitir cancelar el teletransporte con clic derecho o Escape.
        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape))
        {
            teleportTarget = null;
            CombatToastUI.Show("Teletransporte cancelado.", false);
            TransitionToState0();
            return;
        }

        TileClick hoveredTile = RaycastTileUnderCursor(out _);
        GridCellHighlighter.SetCardPreview(card, sourceUnit, hoveredTile, teleportTarget);

        // Esperar a que el jugador termine de seleccionar una casilla.
        if (!Input.GetMouseButtonUp(0))
            return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (!Physics.Raycast(ray, out hit))
            return;

        TileClick destination = hit.collider.GetComponentInParent<TileClick>();
        if (destination == null)
        {
            Unit hitUnit = hit.collider.GetComponentInParent<Unit>();
            if (hitUnit != null && GridControler.Instance != null)
                destination = GridControler.Instance.GetTile(hitUnit.currentCell);
        }

        if (destination == null)
        {
            Debug.Log("Seleccioná una casilla del tablero.");
            CombatToastUI.Show("Seleccioná una casilla del tablero.");
            return;
        }

        if (card == null || teleportTarget == null || sourceUnit == null)
        {
            teleportTarget = null;
            TransitionToState0();
            return;
        }

        int finalCost = sourceUnit.GetCardCost(card);

        if (Manager.Instance.player.currentPoints < finalCost)
        {
            Debug.Log("No tenés suficientes puntos para jugar esta carta.");
            CombatToastUI.Show("No tenés suficientes puntos para jugar esta carta.");
            teleportTarget = null;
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
            CompletePlayedCard(card, sourceUnit, finalCost);
        }
        else
        {
            Debug.Log("No se pudo teletransportar. Seleccioná otro destino.");
        }
    }

    private TileClick RaycastTileUnderCursor(out Unit hitUnit)
    {
        hitUnit = null;
        if (Camera.main == null)
            return null;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return null;

        TileClick tile = hit.collider.GetComponentInParent<TileClick>();
        hitUnit = hit.collider.GetComponentInParent<Unit>();

        if (tile == null && hitUnit != null && GridControler.Instance != null)
            tile = GridControler.Instance.GetTile(hitUnit.currentCell);

        return tile;
    }

    private void CompletePlayedCard(CardSO card, Unit sourceUnit, int finalCost)
    {
        GridCellHighlighter.ClearCardPreview();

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
