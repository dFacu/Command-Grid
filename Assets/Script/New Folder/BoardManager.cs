using System.Collections.Generic;
using UnityEngine;

public enum Owner { Player, AI }

/// <summary>
/// Puente de compatibilidad hacia GridControler.Instance para mantener
/// las referencias de la escena sin duplicar el estado de ocupación.
/// </summary>
public class BoardManager : MonoBehaviour
{
    public static BoardManager Instance;
    public Transform tilesParent;
    public Vector2 origin = Vector2.zero;
    public float spacing = 1f;

    void Awake()
    {
        Instance = this;
    }

    public Vector3 CellToWorld(Vector2Int cell)
    {
        return new Vector3(cell.x * spacing, 0.5f, cell.y * spacing);
    }

    public bool IsCellFree(Vector2Int cell)
    {
        TileClick tile = GetTile(cell);
        return tile != null && tile.IsFree();
    }

    public GameObject GetUnitAt(Vector2Int cell)
    {
        TileClick tile = GetTile(cell);
        return tile != null ? tile.unitInCell : null;
    }

    public TileClick GetTile(Vector2Int cell)
    {
        return GridControler.Instance != null
            ? GridControler.Instance.GetTile(cell)
            : null;
    }

    public List<TileClick> GetAreaTiles(Vector2Int centerCell, AreaShape shape, int size)
    {
        return GridControler.Instance != null
            ? GridControler.Instance.GetAreaTiles(centerCell, shape, size)
            : new List<TileClick>();
    }
}