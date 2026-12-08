using UnityEngine;
using static TurnManager;

public class GridCellHighlighter : MonoBehaviour
{
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock propertyBlock;
    private Color originalColor;

    public Color highlightColor = Color.cadetBlue;
    public Color posColor = Color.green;
    public Color negColor = Color.red;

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
    }

    private void OnMouseEnter()
    {
        if (meshRenderer == null || gridCell == null)
            return;

        if (TurnManager.Instance != null &&
            (TurnManager.Instance.IsGameOver || TurnManager.Instance.currentTurn == TurnState.EnemyTurn))
        {
            ApplyColor(highlightColor);
            return;
        }

        Unit selectedUnit = Manager.Instance != null && Manager.Instance.player != null
            ? Manager.Instance.player.selectedUnit
            : null;

        if (selectedUnit == null)
        {
            ApplyColor(highlightColor);
            return;
        }

        if (!gridCell.IsFree())
        {
            ApplyColor(negColor);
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

        ApplyColor(distance <= availableMovement ? posColor : negColor);
    }

    private void OnMouseExit()
    {
        if (meshRenderer == null)
            return;

        if (gridCell != null && gridCell.hasTrap)
        {
            ApplyColor(new Color(0.2f, 0.8f, 1f));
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
