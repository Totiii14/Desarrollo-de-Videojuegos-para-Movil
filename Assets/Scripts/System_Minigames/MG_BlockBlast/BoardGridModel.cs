using System.Collections.Generic;

public class BoardGridModel
{
    private readonly int[,] grid = new int[8, 8];

    // B�feres pre-alocados para Zero-Alloc en limpieza de l�neas
    private readonly List<int> rowsToClear = new List<int>(8);
    private readonly List<int> colsToClear = new List<int>(8);

    public void ResetBoard()
    {
        for (int x = 0; x < 8; x++)
            for (int y = 0; y < 8; y++)
                grid[x, y] = 0;
    }

    public bool CanPlace(BlockShapeData shape, int pivotX, int pivotY)
    {
        var offsets = shape.LocalOffsets;
        int count = offsets.Count;
        for (int i = 0; i < count; i++)
        {
            int checkX = pivotX + offsets[i].x;
            int checkY = pivotY + offsets[i].y;

            // Fuera de l�mites
            if (checkX < 0 || checkX >= 8 || checkY < 0 || checkY >= 8) return false;
            // Casilla ocupada
            if (grid[checkX, checkY] == 1) return false;
        }
        return true;
    }

    public void PlaceShape(BlockShapeData shape, int pivotX, int pivotY)
    {
        var offsets = shape.LocalOffsets;
        int count = offsets.Count;
        for (int i = 0; i < count; i++)
        {
            grid[pivotX + offsets[i].x, pivotY + offsets[i].y] = 1;
        }
    }

    public void EvaluateLines(out List<int> clearedRows, out List<int> clearedCols)
    {
        rowsToClear.Clear();
        colsToClear.Clear();

        // Check filas
        for (int y = 0; y < 8; y++)
        {
            bool isFull = true;
            for (int x = 0; x < 8; x++) if (grid[x, y] == 0) { isFull = false; break; }
            if (isFull) rowsToClear.Add(y);
        }

        // Check columnas
        for (int x = 0; x < 8; x++)
        {
            bool isFull = true;
            for (int y = 0; y < 8; y++) if (grid[x, y] == 0) { isFull = false; break; }
            if (isFull) colsToClear.Add(x);
        }

        // Limpieza l�gica en matriz
        for (int i = 0; i < rowsToClear.Count; i++)
            for (int x = 0; x < 8; x++) grid[x, rowsToClear[i]] = 0;

        for (int i = 0; i < colsToClear.Count; i++)
            for (int y = 0; y < 8; y++) grid[colsToClear[i], y] = 0;

        clearedRows = rowsToClear;
        clearedCols = colsToClear;
    }

    public bool HasAnyValidMove(List<BlockShapeData> availableShapes)
    {
        int shapeCount = availableShapes.Count;
        for (int s = 0; s < shapeCount; s++)
        {
            if (availableShapes[s] == null) continue;
            for (int x = 0; x < 8; x++)
            {
                for (int y = 0; y < 8; y++)
                {
                    if (CanPlace(availableShapes[s], x, y)) return true;
                }
            }
        }
        return false;
    }
}