using System.Collections.Generic;
using UnityEngine;

public class GridControler : MonoBehaviour
{
    public static GridControler Instance;

    [SerializeField] GameObject tile;

    public int width = 8;
    public int height = 5;

    [Header("Reglas de Invocación")]
    [Tooltip("Cantidad de columnas iniciales del lado de cada jugador donde siempre se puede invocar.")]
    public int baseSpawnColumns = 2;

    [Tooltip("Radio en casillas alrededor del Comandante propio (incluye diagonales) donde también se puede invocar.")]
    public int commanderSpawnRadius = 1;

    public List<GameObject> gridObject = new List<GameObject>();

    public GameObject[,] gridCells;

    private void Awake()
    {
        Instance = this;
    }

    public void DashboardGenerator()
    {
        gridCells = new GameObject[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                // Coordenadas lógicas de la celda
                Vector2Int spawnCoords = new Vector2Int(x, z);

                // Convertir a posición en el mundo (X–Z → Vector3)
                Vector3 worldPos = new Vector3(spawnCoords.x, 0f, spawnCoords.y);

                GameObject gridCell = Instantiate(tile, worldPos, Quaternion.identity);
                gridCell.transform.SetParent(transform);

                // Guardar coordenadas lógicas en el TileClick
                TileClick tileClick = gridCell.GetComponent<TileClick>();
                if (tileClick != null)
                {
                    tileClick.cellCoords = spawnCoords;
                }

                gridCells[x, z] = gridCell;
            }
        }
    }

    public bool IsValidCell(Vector2Int cell)
    {
        return gridCells != null &&
               cell.x >= 0 && cell.x < width &&
               cell.y >= 0 && cell.y < height;
    }

    public TileClick GetTile(Vector2Int cell)
    {
        if (!IsValidCell(cell))
            return null;

        GameObject tileObj = gridCells[cell.x, cell.y];
        return tileObj != null ? tileObj.GetComponent<TileClick>() : null;
    }

    public bool CanSpawnUnitAt(Vector2Int cell, PlayerResources owner)
    {
        if (owner == null || !IsValidCell(cell))
            return false;

        TileClick targetTile = GetTile(cell);
        if (targetTile == null || !targetTile.IsFree())
            return false;

        // 1. Zona Base de despliegue de cada jugador (columnas iniciales de su lado).
        if (baseSpawnColumns > 0)
        {
            if (owner.ownerType == Owner.Player && cell.x < baseSpawnColumns)
                return true;

            if (owner.ownerType == Owner.AI && cell.x >= width - baseSpawnColumns)
                return true;
        }

        // 2. Radio de mando alrededor del Comandante propio (permite reforzar el frente si el Comandante avanza).
        if (commanderSpawnRadius > 0)
        {
            Unit commander = owner.GetCommanderUnit();
            if (commander != null && commander is Commander)
            {
                int dx = Mathf.Abs(cell.x - commander.currentCell.x);
                int dy = Mathf.Abs(cell.y - commander.currentCell.y);

                if (Mathf.Max(dx, dy) <= commanderSpawnRadius)
                    return true;
            }
        }

        return false;
    }

    public bool AddObjectToGrid(GameObject obj, Vector2Int gridPosition, PlayerResources owner)
    {
        if (obj == null || owner == null)
            return false;

        TileClick cell = GetTile(gridPosition);
        if (cell == null || !cell.IsFree())
            return false;

        // Convertimos la celda lógica a posición en mundo
        Vector3 worldPos = new Vector3(gridPosition.x, 0.5f, gridPosition.y);

        GameObject newObj = Instantiate(obj, worldPos, Quaternion.identity);
        Unit unitComp = newObj.GetComponent<Unit>();

        if (unitComp != null)
        {
            unitComp.currentCell = gridPosition;
            unitComp.Initialize(owner);
            if (!(unitComp is Commander))
                AudioManager.Play(AudioManager.SfxType.Summon);
        }

        // Determinar hacia dónde mira según quién invoca
        SpriteDirection direccion = newObj.GetComponent<SpriteDirection>();

        if (direccion != null)
        {
            if (owner.ownerType == Owner.Player)
                direccion.MirarDerecha();
            else
                direccion.MirarIzquierda();
        }

        newObj.transform.SetParent(transform);

        gridObject.Add(newObj);
        owner.RegisterUnit(newObj);

        cell.SetUnit(newObj);

        return true;
    }

    public void MoveUnitOnGrid(Unit unit, Vector2Int fromCell, Vector2Int toCell)
    {
        if (unit == null)
            return;

        TileClick oldTile = GetTile(fromCell);
        if (oldTile != null && oldTile.unitInCell == unit.gameObject)
        {
            oldTile.ClearUnit();
        }

        TileClick newTile = GetTile(toCell);
        if (newTile != null)
        {
            newTile.SetUnit(unit.gameObject);
        }
    }

    public void ClearCellIfUnit(Vector2Int cell, GameObject unitObj)
    {
        TileClick tileClick = GetTile(cell);
        if (tileClick != null && tileClick.unitInCell == unitObj)
        {
            tileClick.ClearUnit();
        }

        if (unitObj != null)
        {
            gridObject.Remove(unitObj);
        }
    }

    /// <summary>Comprueba si una celda cae dentro de una forma geométrica básica centrada en center.</summary>
    public static bool IsWithinArea(Vector2Int center, Vector2Int target, AreaShape shape, int size)
    {
        int dx = Mathf.Abs(target.x - center.x);
        int dy = Mathf.Abs(target.y - center.y);

        switch (shape)
        {
            case AreaShape.Single:
                return dx == 0 && dy == 0;

            case AreaShape.Cross:
                return (dx == 0 || dy == 0) && (dx + dy) <= size;

            case AreaShape.Square:
                return dx <= size && dy <= size;

            case AreaShape.Circle:
                return (dx * dx + dy * dy) <= size * size;

            case AreaShape.Line3:
                return dy == 0 && dx <= Mathf.Max(1, size);

            default:
                return false;
        }
    }

    /// <summary>Calcula la distancia en pasos ortogonales del tablero (Manhattan) entre dos celdas.</summary>
    public static int GetGridDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    /// <summary>Fuente única de verdad para saber si una casilla está dentro del alcance de lanzamiento de una carta.</summary>
    public static bool IsCellInCardCastRange(CardSO card, Unit sourceUnit, Vector2Int targetCell)
    {
        if (card == null || sourceUnit == null)
            return false;

        if (card.cardName == "Tormenta de Arcos")
            return true;

        int dx = Mathf.Abs(targetCell.x - sourceUnit.currentCell.x);
        int dy = Mathf.Abs(targetCell.y - sourceUnit.currentCell.y);

        // Las cartas de línea frontal recta solo pueden apuntarse en los 4 ejes ortogonales desde la unidad.
        if (card.cardName == "Aliento de Dragón" || card.cardName == "Falla Sísmica" || card.cardName == "Flecha Perforante")
        {
            int maxLen = card.cardName == "Flecha Perforante" ? 4 : 3;
            bool straightLine = (dx == 0 && dy > 0 && dy <= maxLen) || (dy == 0 && dx > 0 && dx <= maxLen);
            return straightLine;
        }

        if (card.effectType == EffectType.Trap && EffectZone.IsUnitInsideEarthBastion(sourceUnit))
            return true;

        if (card.effectType == EffectType.Teleport && EffectZone.IsUnitInsideNexus(sourceUnit))
            return true;

        return (dx + dy) <= card.distance;
    }

    /// <summary>Devuelve la dirección ortogonal principal entre una unidad origen y la casilla apuntada.</summary>
    public static Vector2Int GetCardinalDirection(Vector2Int from, Vector2Int to)
    {
        Vector2Int diff = to - from;
        if (diff == Vector2Int.zero)
            return Vector2Int.right;

        if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y))
            return new Vector2Int(diff.x >= 0 ? 1 : -1, 0);

        return new Vector2Int(0, diff.y >= 0 ? 1 : -1);
    }

    /// <summary>Comprueba si una celda es afectada por una carta considerando dirección, líneas, áreas 2x2 o tablero completo.</summary>
    public static bool IsWithinCardArea(Vector2Int? originCell, Vector2Int center, Vector2Int target, CardSO card)
    {
        if (card == null)
            return false;

        if (card.cardName == "Tormenta de Arcos")
            return true;

        // Líneas frontales disparadas desde la unidad (3x1 o 4x1).
        if (card.cardName == "Aliento de Dragón" || card.cardName == "Falla Sísmica" || card.cardName == "Flecha Perforante")
        {
            int length = card.cardName == "Flecha Perforante" ? 4 : 3;
            Vector2Int start = originCell ?? (center - Vector2Int.right);
            Vector2Int dir = GetCardinalDirection(start, center);

            for (int step = 1; step <= length; step++)
            {
                if (target == start + dir * step)
                    return true;
            }
            return false;
        }

        // Líneas perpendiculares de 3 casillas centradas en la casilla objetivo.
        if (card.areaShape == AreaShape.Line3)
        {
            Vector2Int dir = originCell.HasValue ? GetCardinalDirection(originCell.Value, center) : Vector2Int.up;
            Vector2Int perp = dir.x != 0 ? Vector2Int.up : Vector2Int.right;
            return target == center || target == center + perp || target == center - perp;
        }

        // Zonas y áreas tácticas de 2x2 casillas.
        if (card.cardName == "Charco Profundo" || card.cardName == "Pira Ardiente" || card.cardName == "Lluvia de Flechas")
        {
            int maxX = Instance != null ? Instance.width - 1 : 7;
            int maxY = Instance != null ? Instance.height - 1 : 4;
            int x0 = center.x >= maxX ? Mathf.Max(0, maxX - 1) : center.x;
            int y0 = center.y >= maxY ? Mathf.Max(0, maxY - 1) : center.y;
            return target.x >= x0 && target.x <= x0 + 1 && target.y >= y0 && target.y <= y0 + 1;
        }

        // Las zonas 3x3 clásicas guardan areaSize = 3 (radio 1).
        int effectiveSize = card.effectType == EffectType.Terrain && card.areaSize >= 3
            ? (card.areaSize - 1) / 2
            : card.areaSize;

        return IsWithinArea(center, target, card.areaShape, effectiveSize);
    }

    public List<TileClick> GetAreaTiles(Vector2Int centerCell, AreaShape shape, int size)
    {
        List<TileClick> tiles = new List<TileClick>();

        if (!IsValidCell(centerCell))
            return tiles;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Vector2Int candidate = new Vector2Int(x, y);
                if (!IsWithinArea(centerCell, candidate, shape, size))
                    continue;

                TileClick areaTile = GetTile(candidate);
                if (areaTile != null)
                {
                    tiles.Add(areaTile);
                }
            }
        }

        return tiles;
    }
}
