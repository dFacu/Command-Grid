using UnityEngine;
using UnityEngine.EventSystems; // Permite detectar entradas táctiles y de mouse mediante el EventSystem de Unity.

public class DragUIObject : MonoBehaviour, IDragHandler, IPointerDownHandler // Interfaces necesarias para gestionar el toque y arrastre en UI.
{
    private RectTransform rectTransform;
    private Canvas canvas;
    private Vector2 originalLocalPointerPosition;
    private Vector3 originalPanelLocalPosition;
    public float movementSensitivity = 1.0f; // Sensibilidad ajustable del movimiento al arrastrar.

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>(); // Obtiene el RectTransform de este objeto.
        canvas = GetComponentInParent<Canvas>(); // Obtiene el Canvas padre donde vive la carta.
    }

    public void OnPointerDown(PointerEventData eventData) // Se ejecuta al presionar sobre la carta.
    {
        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver || TurnManager.Instance.IsPaused || TurnManager.Instance.currentTurn != TurnManager.TurnState.PlayerTurn))
        {
            return;
        }

        if (canvas == null)
            return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out originalLocalPointerPosition); // Convierte la posición tocada a coordenadas locales del Canvas.
        originalPanelLocalPosition = rectTransform.localPosition;
    }

    public void OnDrag(PointerEventData eventData) // Se ejecuta mientras se arrastra la carta.
    {
        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver || TurnManager.Instance.IsPaused || TurnManager.Instance.currentTurn != TurnManager.TurnState.PlayerTurn))
        {
            return;
        }

        if (canvas == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        CardUI card = GetComponent<CardUI>();
        if (card == null)
            return;

        Unit sourceUnit = Manager.Instance.player.selectedUnit;
        int currentCost = card.cardData != null && sourceUnit != null
            ? sourceUnit.GetCardCost(card.cardData)
            : card.cost;

        if (currentCost <= Manager.Instance.player.currentPoints)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas.GetComponent<RectTransform>(), eventData.position, eventData.pressEventCamera, out Vector2 localPointerPosition))
            {
                localPointerPosition /= canvas.scaleFactor;

                // Ajustar el desplazamiento según la sensibilidad configurada.
                Vector3 offsetToOriginal = (localPointerPosition - originalLocalPointerPosition) * movementSensitivity;
                rectTransform.localPosition = originalPanelLocalPosition + offsetToOriginal;
            }
        }
    }
}
