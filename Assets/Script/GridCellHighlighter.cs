using System.Collections.Generic;
using UnityEngine;
using static TurnManager;

public class GridCellHighlighter : MonoBehaviour
{
    private static readonly List<GridCellHighlighter> AllCells = new List<GridCellHighlighter>();

    private static bool isPreviewActive;
    private static CardSO previewCard;
    private static Unit previewSource;
    private static TileClick previewHoveredTile;
    private static Unit previewTeleportTarget;

    public static bool IsCardPreviewActive => isPreviewActive;

    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color originalColor;

    public Color highlightColor = new Color(0.37f, 0.62f, 0.82f, 0.28f);
    public Color posColor = new Color(0.25f, 0.88f, 0.45f, 0.34f);
    public Color negColor = new Color(0.92f, 0.28f, 0.28f, 0.32f);

    private static readonly Color RangeFillColor = new Color(0.24f, 0.68f, 0.84f, 0.24f);
    private static readonly Color ValidTargetColor = new Color(0.22f, 0.88f, 0.45f, 0.44f);
    private static readonly Color AoeFillColor = new Color(0.98f, 0.72f, 0.22f, 0.46f);
    private static readonly Color AoeCenterValidColor = new Color(1.0f, 0.82f, 0.30f, 0.62f);
    private static readonly Color InvalidHoverColor = new Color(0.92f, 0.24f, 0.26f, 0.46f);

    public TileClick gridCell;
    private bool isMouseHovered;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        gridCell = GetComponent<TileClick>();
        propertyBlock = new MaterialPropertyBlock();

        if (!AllCells.Contains(this))
            AllCells.Add(this);

        if (meshRenderer != null && meshRenderer.sharedMaterial != null)
        {
            originalColor = meshRenderer.sharedMaterial.HasProperty("_BaseColor")
                ? meshRenderer.sharedMaterial.GetColor("_BaseColor")
                : meshRenderer.sharedMaterial.color;
        }
        else
        {
            originalColor = new Color(1f, 1f, 1f, 0f);
        }

        ApplyColor(originalColor);
    }

    private void OnDestroy()
    {
        AllCells.Remove(this);
    }

    public static void SetCardPreview(CardSO card, Unit sourceUnit, TileClick hoveredTile, Unit teleportTarget = null)
    {
        if (card == null)
        {
            ClearCardPreview();
            return;
        }

        isPreviewActive = true;
        previewCard = card;
        previewSource = sourceUnit;
        previewHoveredTile = hoveredTile;
        previewTeleportTarget = teleportTarget;

        RefreshAllCells();
    }

    public static void RefreshBoardVisuals()
    {
        RefreshAllCells();
    }

    public static void ClearCardPreview()
    {
        if (!isPreviewActive)
            return;

        isPreviewActive = false;
        previewCard = null;
        previewSource = null;
        previewHoveredTile = null;
        previewTeleportTarget = null;

        RefreshAllCells();
    }

    private static void RefreshAllCells()
    {
        for (int i = AllCells.Count - 1; i >= 0; i--)
        {
            GridCellHighlighter cell = AllCells[i];
            if (cell == null)
            {
                AllCells.RemoveAt(i);
                continue;
            }

            if (isPreviewActive)
                cell.ApplyPreviewVisual();
            else
                cell.ApplyDefaultVisual();
        }
    }

    private void OnMouseEnter()
    {
        isMouseHovered = true;
        if (isPreviewActive)
            return;

        ApplyDefaultVisual();
    }

    private void OnMouseExit()
    {
        isMouseHovered = false;
        if (isPreviewActive)
            return;

        ApplyDefaultVisual();
    }

    private void ApplyDefaultVisual()
    {
        if (meshRenderer == null || gridCell == null)
            return;

        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver || TurnManager.Instance.currentTurn == TurnState.EnemyTurn))
        {
            if (gridCell.hasTrap)
                ApplyColor(new Color(0.2f, 0.8f, 1f, 0.35f));
            else if (EffectZone.TryGetZoneColorAt(gridCell.cellCoords, out Color enemyTurnZoneCol))
                ApplyColor(enemyTurnZoneCol);
            else
                ApplyColor(isMouseHovered ? new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0.24f) : originalColor);
            return;
        }

        Unit selectedUnit = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        if (selectedUnit != null && selectedUnit.CanAct() && !selectedUnit.hasMovedThisTurn)
        {
            int distance = GridControler.GetGridDistance(gridCell.cellCoords, selectedUnit.currentCell);

            if (selectedUnit.CanMoveToCell(gridCell))
            {
                float alpha = isMouseHovered ? 0.42f : 0.22f;
                ApplyColor(new Color(posColor.r, posColor.g, posColor.b, alpha));
                return;
            }

            if (isMouseHovered && distance > 0)
            {
                ApplyColor(new Color(negColor.r, negColor.g, negColor.b, 0.32f));
                return;
            }
        }
        else if (isMouseHovered)
        {
            ApplyColor(new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0.24f));
            return;
        }

        if (gridCell.hasTrap)
        {
            ApplyColor(new Color(0.2f, 0.8f, 1f, 0.35f));
            return;
        }

        if (EffectZone.TryGetZoneColorAt(gridCell.cellCoords, out Color activeZoneColor))
        {
            ApplyColor(activeZoneColor);
            return;
        }

        ApplyColor(originalColor);
    }

    private void ApplyPreviewVisual()
    {
        if (meshRenderer == null || gridCell == null || previewCard == null)
            return;

        PlayerResources player = Manager.Instance != null ? Manager.Instance.player : null;
        if (player == null)
        {
            ApplyDefaultVisual();
            return;
        }

        bool cellInRange = IsCellInCardRange(gridCell, previewCard, previewSource, player, previewTeleportTarget);
        bool hoveredValid = previewHoveredTile != null &&
                            IsCellInCardRange(previewHoveredTile, previewCard, previewSource, player, previewTeleportTarget);

        // Si el mouse está sobre una casilla, resaltar AoE o puntería exacta.
        if (previewHoveredTile != null)
        {
            if (gridCell == previewHoveredTile && !hoveredValid)
            {
                ApplyColor(InvalidHoverColor);
                return;
            }

            if (hoveredValid && IsCellAffectedByHoverAoe(gridCell.cellCoords, previewHoveredTile.cellCoords, previewCard))
            {
                ApplyColor(gridCell == previewHoveredTile ? AoeCenterValidColor : AoeFillColor);
                return;
            }

            if (hoveredValid && gridCell == previewHoveredTile)
            {
                ApplyColor(IsPreferredTargetTile(gridCell, previewCard, player, previewTeleportTarget)
                    ? AoeCenterValidColor
                    : ValidTargetColor);
                return;
            }
        }

        if (cellInRange)
        {
            bool preferred = IsPreferredTargetTile(gridCell, previewCard, player, previewTeleportTarget);
            ApplyColor(preferred ? ValidTargetColor : RangeFillColor);
            return;
        }

        ApplyDefaultVisual();
    }

    private static bool IsCellInCardRange(
        TileClick tile,
        CardSO card,
        Unit sourceUnit,
        PlayerResources player,
        Unit teleportTarget)
    {
        if (tile == null || card == null || player == null)
            return false;

        switch (card.effectType)
        {
            case EffectType.SpawnUnit:
                return GridControler.Instance != null &&
                       GridControler.Instance.CanSpawnUnitAt(tile.cellCoords, player);

            case EffectType.Petrify:
                Unit unitOnTile = tile.unitInCell != null ? tile.unitInCell.GetComponent<Unit>() : null;
                return unitOnTile != null && !unitOnTile.IsImmuneToCardEffects() &&
                       unitOnTile.owner != null && unitOnTile.owner.ownerType != player.ownerType;

            case EffectType.Earthquake:
                return sourceUnit != null && sourceUnit.CanAct() && sourceUnit.CanUseCardElement(card);

            case EffectType.TeamHeal:
                if (sourceUnit == null || !sourceUnit.CanAct() || !sourceUnit.CanUseCardElement(card))
                    return false;

                if (card.cardName == "Tsunami")
                    return true;

                Unit healTarget = tile.unitInCell != null ? tile.unitInCell.GetComponent<Unit>() : null;
                return healTarget != null && !healTarget.IsImmuneToCardEffects() &&
                       healTarget.owner != null && healTarget.owner.ownerType == player.ownerType;

            case EffectType.Teleport:
                if (sourceUnit == null || !sourceUnit.CanAct() || !sourceUnit.CanUseCardElement(card))
                    return false;

                if (teleportTarget == null)
                {
                    Unit candidate = tile.unitInCell != null ? tile.unitInCell.GetComponent<Unit>() : null;
                    return candidate != null && !candidate.isPetrified && !candidate.IsImmuneToCardEffects();
                }

                bool freeOrSelf = tile.IsFree() || tile.unitInCell == teleportTarget.gameObject;
                if (!freeOrSelf)
                    return false;

                return GridControler.IsCellInCardCastRange(card, sourceUnit, tile.cellCoords);

            default:
                if (sourceUnit == null || !sourceUnit.CanAct() || !sourceUnit.CanUseCardElement(card))
                    return false;

                if (card.effectType == EffectType.Trap && tile.hasTrap)
                    return false;

                return GridControler.IsCellInCardCastRange(card, sourceUnit, tile.cellCoords);
        }
    }

    private static bool IsPreferredTargetTile(TileClick tile, CardSO card, PlayerResources player, Unit teleportTarget)
    {
        if (tile == null || card == null || player == null)
            return false;

        Unit unitOnTile = tile.unitInCell != null ? tile.unitInCell.GetComponent<Unit>() : null;

        switch (card.effectType)
        {
            case EffectType.SpawnUnit:
            case EffectType.Trap:
            case EffectType.Terrain:
            case EffectType.Obstacle:
                return true;

            case EffectType.Petrify:
            case EffectType.Damage:
            case EffectType.Debuff:
            case EffectType.Earthquake:
                return unitOnTile != null && !unitOnTile.IsImmuneToCardEffects() &&
                       unitOnTile.owner != null && unitOnTile.owner.ownerType != player.ownerType;

            case EffectType.Heal:
            case EffectType.TeamHeal:
            case EffectType.Shield:
            case EffectType.Buff:
            case EffectType.Ascension:
                return unitOnTile != null && !unitOnTile.IsImmuneToCardEffects() &&
                       unitOnTile.owner != null && unitOnTile.owner.ownerType == player.ownerType;

            case EffectType.AbsoluteBulwark:
                return unitOnTile != null && !unitOnTile.IsImmuneToCardEffects();

            case EffectType.Teleport:
                if (teleportTarget == null)
                    return unitOnTile != null && !unitOnTile.isPetrified && !unitOnTile.IsImmuneToCardEffects();
                return true;

            default:
                return false;
        }
    }

    private static bool IsCellAffectedByHoverAoe(Vector2Int candidateCell, Vector2Int centerCell, CardSO card)
    {
        if (card == null)
            return false;

        if (card.effectType == EffectType.Knockback)
        {
            int manhattan = Mathf.Abs(candidateCell.x - centerCell.x) + Mathf.Abs(candidateCell.y - centerCell.y);
            return manhattan <= card.areaSize;
        }

        if (card.effectType == EffectType.DamageArea ||
            card.effectType == EffectType.Terrain ||
            (card.effectType == EffectType.Obstacle && card.areaShape == AreaShape.Line3))
        {
            Vector2Int? origin = previewSource != null ? (Vector2Int?)previewSource.currentCell : null;
            return GridControler.IsWithinCardArea(origin, centerCell, candidateCell, card);
        }

        return false;
    }

    private void ApplyColor(Color color)
    {
        meshRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", color);
        propertyBlock.SetColor("_BaseColor", color);
        meshRenderer.SetPropertyBlock(propertyBlock);
    }
}
