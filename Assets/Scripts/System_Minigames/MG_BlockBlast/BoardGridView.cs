using System.Collections.Generic;
using UnityEngine;

public class BoardGridView : MonoBehaviour
{
    [Header("Configuración del Tablero")]
    [SerializeField] private BoardCellView cellPrefab;
    [SerializeField] private float cellSize = 1.1f;

    [Header("VFX Pool")]
    [SerializeField] private GameObject lineClearVFXPrefab; // Prefab con AutoDespawnVFX

    private BoardCellView[,] cells = new BoardCellView[8, 8];
    private Vector2 gridOrigin;

    void Awake()
    {
        GenerateGrid();
    }

    void GenerateGrid()
    {
        float offset = (8 * cellSize) / 2f - (cellSize / 2f);
        gridOrigin = new Vector2(-offset, -offset);

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Vector2 pos = gridOrigin + new Vector2(x * cellSize, y * cellSize);
                BoardCellView newCell = Instantiate(cellPrefab, transform);
                newCell.transform.localPosition = pos;
                newCell.gameObject.name = $"Cell_{x}_{y}";
                cells[x, y] = newCell;
            }
        }
    }

    public bool TryGetGridCoordinates(Vector2 worldPos, out int gridX, out int gridY)
    {
        Vector2 localPos = transform.InverseTransformPoint(worldPos);
        int x = Mathf.RoundToInt((localPos.x - gridOrigin.x) / cellSize);
        int y = Mathf.RoundToInt((localPos.y - gridOrigin.y) / cellSize);

        gridX = x;
        gridY = y;

        return x >= 0 && x < 8 && y >= 0 && y < 8;
    }

    public void ShowPreview(BlockShapeData shape, int pivotX, int pivotY)
    {
        var offsets = shape.LocalOffsets;
        for (int i = 0; i < offsets.Count; i++)
        {
            int x = pivotX + offsets[i].x;
            int y = pivotY + offsets[i].y;
            cells[x, y].SetPreview(shape);
        }
    }

    public void ClearPreview()
    {
        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                if (!cells[x, y].IsFilled)
                {
                    cells[x, y].SetEmpty();
                }
            }
        }
    }

    public void BakeShapeVisuals(BlockShapeData shape, int pivotX, int pivotY)
    {
        var offsets = shape.LocalOffsets;
        for (int i = 0; i < offsets.Count; i++)
        {
            int x = pivotX + offsets[i].x;
            int y = pivotY + offsets[i].y;
            cells[x, y].SetFilled(shape);
        }
    }

    public void AnimateLineClears(List<int> rows, List<int> cols)
    {
        // Limpieza de filas
        for (int i = 0; i < rows.Count; i++)
        {
            int r = rows[i];
            for (int x = 0; x < 8; x++)
            {
                SpawnCellVFX(cells[x, r].transform.position);
                cells[x, r].AnimateClear();
            }
        }

        // Limpieza de columnas
        for (int i = 0; i < cols.Count; i++)
        {
            int c = cols[i];
            for (int y = 0; y < 8; y++)
            {
                SpawnCellVFX(cells[c, y].transform.position);
                cells[c, y].AnimateClear();
            }
        }
    }

    private void SpawnCellVFX(Vector3 worldPos)
    {
        if (lineClearVFXPrefab == null) return;

        if (PoolManager.Instance != null)
            PoolManager.Instance.Spawn(lineClearVFXPrefab, worldPos, Quaternion.identity);
    }

    public void ClearAllVisuals()
    {
        for (int x = 0; x < 8; x++)
            for (int y = 0; y < 8; y++)
                if (cells[x, y] != null) cells[x, y].SetEmpty();
    }

    public void KillAllTweens()
    {
        for (int x = 0; x < 8; x++)
            for (int y = 0; y < 8; y++)
                if (cells[x, y] != null) cells[x, y].KillTweens();
    }
}