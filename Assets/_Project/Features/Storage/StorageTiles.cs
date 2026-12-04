using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class StorageTiles
{
    private const float MinAlpha = 0.005f;

    private readonly StorageConfig _config;
    private readonly StorageGrid _grid;
    private readonly Color[,] _shown;
    private readonly int[,] _levels;
    private readonly List<Vector3> _vertices = new();
    private readonly List<Color> _colors = new();
    private readonly Mesh _mesh;

    public StorageTiles(StorageGrid grid, StorageConfig config)
    {
        _grid = grid;
        _config = config;
        _shown = new Color[grid.Size.x, grid.Size.y];
        _levels = new int[grid.Size.x, grid.Size.y];
        _mesh = CreateMesh(grid.Size.x * grid.Size.y);
    }

    public void Draw(Matrix4x4 pose, MaterialPropertyBlock block, bool active, float heldHeight, RectInt highlight,
                     bool highlighted, Color lit, float deltaTime)
    {
        _vertices.Clear();
        _colors.Clear();
        float blend = 1f - Mathf.Exp(-3f * deltaTime / Mathf.Max(_config.FadeTime, 0.01f));
        float gap = _config.TileGap;
        float tile = StorageGrid.TileSize;
        Vector2Int size = _grid.Size;
        bool visible = false;

        for (int y = 0; y < size.y; y++)
            for (int x = 0; x < size.x; x++)
            {
                int level = _grid.LevelAt(x, y);
                if (level != _levels[x, y])
                {
                    _levels[x, y] = level;
                    _shown[x, y] = Color.clear;
                }

                Color target = !active || !_grid.CanStackAt(x, y) ? Color.clear
                    : highlighted && highlight.Contains(new Vector2Int(x, y)) ? lit
                    : _grid.FitsHeight(x, y, heldHeight) ? _config.DimTile
                    : Color.clear;

                Color shown = Fade(_shown[x, y], target, blend);
                _shown[x, y] = shown;
                visible |= shown.a > 0f;

                float minX = (x - size.x * 0.5f) * tile + gap;
                float minZ = (y - size.y * 0.5f) * tile + gap;
                float maxX = minX + tile - gap * 2f;
                float maxZ = minZ + tile - gap * 2f;
                float top = level * tile + _config.TileLift;
                _vertices.Add(new Vector3(minX, top, minZ));
                _vertices.Add(new Vector3(minX, top, maxZ));
                _vertices.Add(new Vector3(maxX, top, maxZ));
                _vertices.Add(new Vector3(maxX, top, minZ));
                for (int i = 0; i < 4; i++)
                    _colors.Add(shown);
            }

        if (!visible)
            return;

        _mesh.SetVertices(_vertices);
        _mesh.SetColors(_colors);
        _mesh.RecalculateBounds();

        RenderParams parameters = new(_config.Overlay)
        {
            matProps = block,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false
        };
        Graphics.RenderMesh(parameters, _mesh, 0, pose);
    }

    public void Dispose()
    {
        Object.Destroy(_mesh);
    }

    private static Color Fade(Color shown, Color target, float blend)
    {
        if (target.a <= 0f)
            target = new Color(shown.r, shown.g, shown.b, 0f);
        else if (shown.a <= 0f)
            shown = new Color(target.r, target.g, target.b, 0f);

        shown = Color.Lerp(shown, target, blend);
        if (target.a <= 0f && shown.a < MinAlpha)
            shown.a = 0f;
        return shown;
    }

    private static Mesh CreateMesh(int count)
    {
        int[] indices = new int[count * 6];
        for (int tile = 0; tile < count; tile++)
        {
            indices[tile * 6] = tile * 4;
            indices[tile * 6 + 1] = tile * 4 + 1;
            indices[tile * 6 + 2] = tile * 4 + 2;
            indices[tile * 6 + 3] = tile * 4;
            indices[tile * 6 + 4] = tile * 4 + 2;
            indices[tile * 6 + 5] = tile * 4 + 3;
        }

        Mesh mesh = new() { name = "Tiles" };
        mesh.MarkDynamic();
        mesh.vertices = new Vector3[count * 4];
        mesh.triangles = indices;
        return mesh;
    }
}
