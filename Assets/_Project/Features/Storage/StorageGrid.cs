using System.Collections.Generic;
using UnityEngine;

public class StorageGrid
{
    public const float TileSize = 0.1f;
    private const float HeightTolerance = 0.001f;

    private readonly List<StorableItem>[,] _stacks;
    private readonly float[,] _ceilings;

    public StorageGrid(Vector2Int size, float[,] ceilings)
    {
        Size = size;
        _ceilings = ceilings;
        _stacks = new List<StorableItem>[size.x, size.y];
        for (int x = 0; x < size.x; x++)
            for (int y = 0; y < size.y; y++)
                _stacks[x, y] = new List<StorableItem>();
    }

    public Vector2Int Size { get; }

    public bool IsEmpty
    {
        get
        {
            foreach (List<StorableItem> stack in _stacks)
                if (stack.Count > 0)
                    return false;

            return true;
        }
    }

    public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Size.x && y < Size.y;

    public int LevelAt(int x, int y)
    {
        List<StorableItem> stack = _stacks[x, y];
        return stack.Count == 0 ? 0 : stack[^1].Level + stack[^1].Size.y;
    }

    public bool CanStackAt(int x, int y)
    {
        List<StorableItem> stack = _stacks[x, y];
        return stack.Count == 0 || stack[^1].Stackable;
    }

    public bool FitsHeight(int x, int y, float height) =>
        _ceilings[x, y] - LevelAt(x, y) * TileSize + HeightTolerance >= height;

    public RectInt Fit(Vector2 point, Vector2Int footprint, out bool fits)
    {
        fits = footprint.x <= Size.x && footprint.y <= Size.y;
        int x = Mathf.Clamp(Mathf.RoundToInt(point.x - footprint.x * 0.5f), 0, Mathf.Max(Size.x - footprint.x, 0));
        int y = Mathf.Clamp(Mathf.RoundToInt(point.y - footprint.y * 0.5f), 0, Mathf.Max(Size.y - footprint.y, 0));
        return new RectInt(x, y, footprint.x, footprint.y);
    }

    public bool CanPlace(RectInt rect, int level, int itemHeight)
    {
        if (rect.xMin < 0 || rect.yMin < 0 || rect.xMax > Size.x || rect.yMax > Size.y)
            return false;

        float top = (level + itemHeight) * TileSize;
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                if (LevelAt(x, y) != level || !CanStackAt(x, y) || top > _ceilings[x, y] + HeightTolerance)
                    return false;

        return true;
    }

    public void Add(StorableItem item, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                _stacks[x, y].Add(item);
    }

    public void Remove(StorableItem item, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
                _stacks[x, y].Remove(item);
    }

    public bool Supports(StorableItem item, RectInt rect)
    {
        for (int x = rect.xMin; x < rect.xMax; x++)
            for (int y = rect.yMin; y < rect.yMax; y++)
            {
                List<StorableItem> stack = _stacks[x, y];
                if (stack.Count > 0 && stack[^1] != item)
                    return true;
            }

        return false;
    }
}
