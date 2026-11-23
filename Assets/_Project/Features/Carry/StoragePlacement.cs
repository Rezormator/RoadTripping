using UnityEngine;

public readonly struct StoragePlacement
{
    public StoragePlacement(StorageGrid grid, Vector2Int cell, Vector2Int size, bool rotated, bool isFree)
    {
        Grid = grid;
        Cell = cell;
        Size = size;
        Rotated = rotated;
        IsFree = isFree;
    }

    public StorageGrid Grid { get; }
    public Vector2Int Cell { get; }
    public Vector2Int Size { get; }
    public bool Rotated { get; }
    public bool IsFree { get; }
}
