using UnityEngine;
using static TurnManager;

public class GridCellHighlighter : MonoBehaviour
{
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color originalColor;

    public Color highlightColor = new Color(0.37f, 0.62f, 0.82f, 0.28f);
    public Color posColor = new Color(0.25f, 0.88f, 0.45f, 0.34f);
    public Color negColor = new Color(0.92f, 0.28f, 0.28f, 0.32f);

    public TileClick gridCell;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        gridCell = GetComponent<TileClick>();
        propertyBlock = new MaterialPropertyBlock();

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

    private void OnMouseEnter()
    {
        if (meshRenderer == null || gridCell == null)
            return;

        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver || TurnManager.Instance.currentTurn == TurnState.EnemyTurn))
        {
            ApplyColor(new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0.24f));
            return;
        }

        Unit selectedUnit = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        if (selectedUnit == null)
        {
            ApplyColor(new Color(highlightColor.r, highlightColor.g, highlightColor.b, 0.24f));
            return;
        }

        if (!gridCell.IsFree())
        {
            ApplyColor(new Color(negColor.r, negColor.g, negColor.b, 0.32f));
            return;
        }

        int distance = Mathf.Abs(
            gridCell.cellCoords.x - selectedUnit.currentCell.x
        ) + Mathf.Abs(
            gridCell.cellCoords.y - selectedUnit.currentCell.y
        );

        int availableMovement = EffectZone.GetMovementRange(
            selectedUnit,
            gridCell.cellCoords
        );

        Color target = distance <= availableMovement
            ? new Color(posColor.r, posColor.g, posColor.b, 0.34f)
            : new Color(negColor.r, negColor.g, negColor.b, 0.30f);

        ApplyColor(target);
    }

    private void OnMouseExit()
    {
        if (meshRenderer == null)
            return;

        if (gridCell != null && gridCell.hasTrap)
        {
            ApplyColor(new Color(0.2f, 0.8f, 1f, 0.35f));
            return;
        }

        ApplyColor(originalColor);
    }

    private void ApplyColor(Color color)
    {
        meshRenderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor("_Color", color);
        propertyBlock.SetColor("_BaseColor", color);
        meshRenderer.SetPropertyBlock(propertyBlock);
    }
}
