using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Panel de inspección rápida (hover o clic derecho) para unidades, pasivas, zonas activas y trampas del tablero.
/// </summary>
public class BoardTooltipUI : MonoBehaviour
{
    public static BoardTooltipUI Instance { get; private set; }

    [Header("Referencias de UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private RectTransform panelRect;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI subtitleText;
    [SerializeField] private TextMeshProUGUI bodyText;

    [Header("Comportamiento")]
    [SerializeField] private float hoverDelay = 0.22f;
    [SerializeField] private float longPressDelay = 0.38f;
    [SerializeField] private Vector2 cursorOffset = new Vector2(18f, -18f);

    private RectTransform canvasRect;
    private Canvas parentCanvas;
    private Camera mainCamera;

    private Vector2Int lastHoveredCell = new Vector2Int(-999, -999);
    private float hoverTimer;
    private bool isShowing;
    private bool isLongPressing;
    private float longPressTimer;
    private Vector2 longPressStartPos;

    private void Awake()
    {
        Instance = this;
        parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
            canvasRect = parentCanvas.GetComponent<RectTransform>();

        mainCamera = Camera.main;

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        Hide();
    }

    private void Update()
    {
        if (ShouldSuppressTooltip())
        {
            ResetHover();
            return;
        }

        Vector2 pointerPos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;

        if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
        {
            isLongPressing = true;
            longPressStartPos = pointerPos;
            longPressTimer = 0f;
            if (isShowing) Hide();
        }
        else if (Input.GetMouseButton(0) || Input.touchCount > 0)
        {
            if (Vector2.Distance(longPressStartPos, pointerPos) > 14f)
            {
                isLongPressing = false;
                ResetHover();
                return;
            }

            if (isLongPressing)
                longPressTimer += Time.unscaledDeltaTime;
        }
        else
        {
            isLongPressing = false;
            longPressTimer = 0f;
        }

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            ResetHover();
            return;
        }

        if (!TryRaycastBoard(out TileClick tile, out Unit directUnit))
        {
            ResetHover();
            return;
        }

        Unit unit = ResolveUnit(tile, directUnit);
        Vector2Int cellCoords = tile != null ? tile.cellCoords : unit.currentCell;

        List<EffectZone> activeZones = GetZonesAtCell(cellCoords);
        bool hasTrap = tile != null && tile.hasTrap;

        if (unit == null && activeZones.Count == 0 && !hasTrap)
        {
            ResetHover();
            return;
        }

        bool rightClicked = Input.GetMouseButtonDown(1);
        bool touchLongPressed = isLongPressing && longPressTimer >= longPressDelay;
        bool mouseHoverAllowed = Input.touchCount == 0 && Input.mousePresent;

        if (cellCoords != lastHoveredCell)
        {
            lastHoveredCell = cellCoords;
            hoverTimer = 0f;
            if (!rightClicked && !touchLongPressed)
                Hide();
        }
        else if (mouseHoverAllowed)
        {
            hoverTimer += Time.unscaledDeltaTime;
        }

        if (rightClicked || touchLongPressed || (mouseHoverAllowed && hoverTimer >= hoverDelay))
        {
            ShowInspectData(unit, tile, activeZones, hasTrap);
            UpdateTooltipPosition(pointerPos);
        }
    }

    private bool ShouldSuppressTooltip()
    {
        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver || TurnManager.Instance.IsPaused))
            return true;

        if (GridCellHighlighter.IsCardPreviewActive)
            return true;

        return false;
    }

    private void ResetHover()
    {
        lastHoveredCell = new Vector2Int(-999, -999);
        hoverTimer = 0f;
        if (isShowing)
            Hide();
    }

    public void Hide()
    {
        isShowing = false;
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    private bool TryRaycastBoard(out TileClick tile, out Unit unit)
    {
        tile = null;
        unit = null;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (mainCamera == null)
            return false;

        Vector2 rayPos = Input.touchCount > 0 ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
        Ray ray = mainCamera.ScreenPointToRay(rayPos);
        if (!Physics.Raycast(ray, out RaycastHit hit))
            return false;

        tile = hit.collider.GetComponentInParent<TileClick>();
        unit = hit.collider.GetComponentInParent<Unit>();

        if (tile == null && unit != null && GridControler.Instance != null)
            tile = GridControler.Instance.GetTile(unit.currentCell);

        return tile != null || unit != null;
    }

    private static Unit ResolveUnit(TileClick tile, Unit directUnit)
    {
        if (directUnit != null)
            return directUnit;

        if (tile != null && tile.unitInCell != null)
            return tile.unitInCell.GetComponent<Unit>();

        return null;
    }

    private static List<EffectZone> GetZonesAtCell(Vector2Int cell)
    {
        List<EffectZone> result = new List<EffectZone>();
        EffectZone[] allZones = FindObjectsByType<EffectZone>();

        foreach (EffectZone zone in allZones)
        {
            if (zone != null && zone.ContainsCell(cell))
                result.Add(zone);
        }

        return result;
    }

    private void ShowInspectData(Unit unit, TileClick tile, List<EffectZone> zones, bool hasTrap)
    {
        isShowing = true;
        if (panelRoot != null && !panelRoot.activeSelf)
            panelRoot.SetActive(true);

        StringBuilder body = new StringBuilder();

        if (unit != null)
        {
            bool isPlayer = unit.owner == null || unit.owner.ownerType == Owner.Player;
            string cleanName = unit.name.Replace("(Clone)", "").Trim();
            string teamTag = isPlayer ? "Aliado" : "Enemigo";

            if (titleText != null)
                titleText.text = $"{cleanName} ({teamTag})";

            if (subtitleText != null)
            {
                string elemName = GetElementSpanish(unit.HasElement);
                string shieldInfo = unit.shield > 0 ? $" | Escudo: {unit.shield}" : string.Empty;
                subtitleText.text = $"{elemName} | Vida: {unit.health}/{unit.maxHealth}{shieldInfo}";
            }

            if (unit.isBulwarkProtected)
                body.AppendLine($"• Baluarte Absoluto ({unit.bulwarkTurnsRemaining} ronda/s): inmune a cartas, sin acciones");
            else if (unit.isPetrified)
                body.AppendLine($"• Petrificado ({unit.petrifiedTurns} turno/s)");
            else if (unit.hasMovedThisTurn)
                body.AppendLine("• Movimiento ya utilizado este turno");
            else
                body.AppendLine($"• Movimiento disponible ({EffectZone.GetMovementRange(unit)} cas.)");

            if (unit.hasAscension)
                body.AppendLine($"• Ascenso ({unit.ascensionTurnsElapsed}/{unit.ascensionMaxTurns}t): +{unit.GetAscensionDamageBonus()} daño en ataques");

            string passiveText = GetUnitPassiveDescription(unit);
            if (!string.IsNullOrEmpty(passiveText))
                body.AppendLine(passiveText);
        }
        else if (zones.Count > 0)
        {
            EffectZone primary = zones[0];
            string zoneName = primary.cardData != null && !string.IsNullOrEmpty(primary.cardData.cardName)
                ? primary.cardData.cardName
                : "Zona Activa";

            if (titleText != null)
                titleText.text = zoneName;

            if (subtitleText != null)
                subtitleText.text = $"Terreno ({primary.turnsRemaining} turno/s restantes)";
        }
        else if (hasTrap && tile != null)
        {
            if (titleText != null)
                titleText.text = "Trampa Elemental";

            if (subtitleText != null)
                subtitleText.text = $"Casilla ({tile.cellCoords.x}, {tile.cellCoords.y})";
        }

        if (zones.Count > 0)
        {
            foreach (EffectZone z in zones)
            {
                if (z == null || z.cardData == null)
                    continue;

                string zName = string.IsNullOrEmpty(z.cardData.cardName) ? z.cardData.name : z.cardData.cardName;
                string zDesc = string.IsNullOrEmpty(z.cardData.description)
                    ? "Zona con efecto táctico."
                    : z.cardData.description;
                body.AppendLine($"• Zona {zName} ({z.turnsRemaining}t): {zDesc}");
            }
        }

        if (hasTrap && tile != null)
        {
            body.AppendLine($"• Trampa activa: {tile.trapDamage} de daño al ingresar.");
        }

        if (bodyText != null)
            bodyText.text = body.ToString().TrimEnd();

        if (panelRect != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(panelRect);
    }

    private void UpdateTooltipPosition(Vector2 screenPoint)
    {
        if (panelRect == null || canvasRect == null)
            return;

        Camera uiCam = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? parentCanvas.worldCamera
            : null;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCam, out Vector2 localPoint))
            return;

        Vector2 size = panelRect.rect.size;
        Rect bounds = canvasRect.rect;

        Vector2 targetPos = localPoint + cursorOffset;

        // Voltear horizontal/verticalmente si se acerca al borde de la pantalla.
        if (targetPos.x + size.x > bounds.xMax - 12f)
            targetPos.x = localPoint.x - size.x - Mathf.Abs(cursorOffset.x);

        if (targetPos.y - size.y < bounds.yMin + 12f)
            targetPos.y = localPoint.y + size.y + Mathf.Abs(cursorOffset.y);

        targetPos.x = Mathf.Clamp(targetPos.x, bounds.xMin + 12f, bounds.xMax - size.x - 12f);
        targetPos.y = Mathf.Clamp(targetPos.y, bounds.yMin + size.y + 12f, bounds.yMax - 12f);

        panelRect.anchoredPosition = targetPos;
    }

    private static string GetElementSpanish(Element element)
    {
        switch (element)
        {
            case Element.Fire: return "Fuego";
            case Element.Water: return "Agua";
            case Element.Earth: return "Tierra";
            case Element.Air: return "Aire";
            case Element.All: return "Todos";
            default: return "Neutral";
        }
    }

    private static string GetUnitPassiveDescription(Unit unit)
    {
        if (unit.hasKalyarPassive)
            return "• Pasiva: En zona de Agua potencia +1 tus curaciones.";
        if (unit.hasHeraldoPassive)
            return "• Pasiva: Cartas de Fuego +1 daño y reacción al movimiento enemigo.";
        if (unit.hasOrquestadorPassive)
            return "• Pasiva: Convergencia y Resonancia Elemental al alternar elementos.";
        if (unit.hasSagePassive)
            return "• Pasiva: Invocar unidades de Tierra otorga +1 escudo a aliados.";
        if (unit.GetComponent<Commander>() != null)
            return "• Comandante: Puedes invocar aliados a su alrededor.";

        return string.Empty;
    }
}
