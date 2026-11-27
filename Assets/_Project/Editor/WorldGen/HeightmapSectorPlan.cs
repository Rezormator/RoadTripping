using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace RoadTripping.EditorTools.WorldGen
{
    public sealed class HeightmapSectorPlan : ISectorPlan
    {
        private const float TileSize = 200f;
        private const int Res = 65;
        private const float TerrainHeight = 250f;
        private const float Origin = -4400f;

        private readonly Dictionary<Vector2Int, float[,]> m_Heights = new Dictionary<Vector2Int, float[,]>();

        public int Index { get; }
        public RoadPath Road { get; }
        public float RoadFromS => Road.FirstS;
        public float RoadToS => Road.LastS;

        public HeightmapSectorPlan(int sector)
        {
            Index = sector;
            string output = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Heightmaps", "output");

            string[] manifest = File.ReadAllLines(Path.Combine(output, "manifest.csv"));
            for (int i = 1; i < manifest.Length; i++)
            {
                string[] c = manifest[i].Split(',');
                if (int.Parse(c[6]) != sector)
                    continue;
                var key = new Vector2Int(int.Parse(c[2]), int.Parse(c[3]));
                byte[] bytes = File.ReadAllBytes(Path.Combine(output, "tiles", c[1] + ".raw"));
                var h = new float[Res, Res];
                for (int r = 0; r < Res; r++)
                for (int col = 0; col < Res; col++)
                    h[r, col] = System.BitConverter.ToUInt16(bytes, (r * Res + col) * 2) / 65535f * TerrainHeight;
                m_Heights[key] = h;
            }

            var control = new List<Vector2>();
            foreach (string line in File.ReadAllLines(Path.Combine(output, "road.csv")))
            {
                string[] c = line.Split(',');
                if (c.Length < 5 || !float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x))
                    continue;
                if (int.Parse(c[4]) != sector)
                    continue;
                control.Add(new Vector2(x, float.Parse(c[3], CultureInfo.InvariantCulture)));
            }
            Road = new RoadPath(control, 0f);
            Road.SetProfile(Height, 4f, 0.1f);
        }

        public HashSet<Vector2Int> Tiles(float tileSize)
        {
            int shift = Mathf.RoundToInt(-Origin / TileSize);
            var tiles = new HashSet<Vector2Int>();
            foreach (Vector2Int k in m_Heights.Keys)
                tiles.Add(new Vector2Int(k.x - shift, k.y - shift));
            return tiles;
        }

        public float Height(float x, float z)
        {
            float fx = (x - Origin) / TileSize, fz = (z - Origin) / TileSize;
            int gx = Mathf.FloorToInt(fx), gz = Mathf.FloorToInt(fz);
            if (!m_Heights.TryGetValue(new Vector2Int(gx, gz), out float[,] h))
            {
                if (Mathf.Approximately(fx, gx) && m_Heights.TryGetValue(new Vector2Int(gx - 1, gz), out h)) gx--;
                else if (Mathf.Approximately(fz, gz) && m_Heights.TryGetValue(new Vector2Int(gx, gz - 1), out h)) gz--;
                else if (Mathf.Approximately(fx, gx) && Mathf.Approximately(fz, gz) && m_Heights.TryGetValue(new Vector2Int(gx - 1, gz - 1), out h)) { gx--; gz--; }
                else return 0f;
            }
            float c = Mathf.Clamp((fx - gx) * (Res - 1), 0f, Res - 1);
            float r = Mathf.Clamp((fz - gz) * (Res - 1), 0f, Res - 1);
            int c0 = Mathf.Min((int)c, Res - 2), r0 = Mathf.Min((int)r, Res - 2);
            float tc = c - c0, tr = r - r0;
            float a = Mathf.Lerp(h[r0, c0], h[r0, c0 + 1], tc);
            float b = Mathf.Lerp(h[r0 + 1, c0], h[r0 + 1, c0 + 1], tc);
            return Mathf.Lerp(a, b, tr);
        }

        public bool IsSolid(float x, float z) => true;
    }
}
