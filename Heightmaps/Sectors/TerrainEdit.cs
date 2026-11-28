using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

public static class TerrainEdit
{
    const int Res = 65;
    const float TileSize = 200f;
    const float Height = 250f;
    const float Origin = -4400f;

    class Tile { public string Name; public int X, Z, Sector; public float[,] H; public bool Dirty; }

    static string output;
    static Dictionary<string, Tile> tiles;
    static List<float[]> road;

    public static void Open(string outputFolder)
    {
        output = outputFolder;
        tiles = new Dictionary<string, Tile>();
        var lines = File.ReadAllLines(Path.Combine(output, "manifest.csv"));
        for (int i = 1; i < lines.Length; i++)
        {
            var c = lines[i].Split(',');
            var t = new Tile { Name = c[1], X = int.Parse(c[2]), Z = int.Parse(c[3]), Sector = int.Parse(c[6]) };
            tiles[t.X + "_" + t.Z] = t;
        }
        road = new List<float[]>();
        foreach (var l in File.ReadAllLines(Path.Combine(output, "road.csv")))
        {
            var c = l.Split(',');
            float x;
            if (!float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x)) continue;
            road.Add(new[] { x, float.Parse(c[3], CultureInfo.InvariantCulture), float.Parse(c[2], CultureInfo.InvariantCulture) });
        }
    }

    public static void Save()
    {
        foreach (var t in tiles.Values)
        {
            if (!t.Dirty) continue;
            var b = new byte[Res * Res * 2];
            for (int r = 0; r < Res; r++)
            for (int c = 0; c < Res; c++)
            {
                float v = Math.Max(0f, Math.Min(1f, t.H[r, c] / Height));
                ushort u = (ushort)Math.Round(v * 65535f);
                b[(r * Res + c) * 2] = (byte)(u & 0xFF);
                b[(r * Res + c) * 2 + 1] = (byte)(u >> 8);
            }
            File.WriteAllBytes(Path.Combine(output, "tiles", t.Name + ".raw"), b);
            t.Dirty = false;
        }
    }

    static float[,] H(Tile t)
    {
        if (t.H != null) return t.H;
        var b = File.ReadAllBytes(Path.Combine(output, "tiles", t.Name + ".raw"));
        t.H = new float[Res, Res];
        for (int r = 0; r < Res; r++)
        for (int c = 0; c < Res; c++)
            t.H[r, c] = BitConverter.ToUInt16(b, (r * Res + c) * 2) / 65535f * Height;
        return t.H;
    }

    static float WX(Tile t, int c) { return Origin + t.X * TileSize + c * TileSize / (Res - 1); }
    static float WZ(Tile t, int r) { return Origin + t.Z * TileSize + r * TileSize / (Res - 1); }

    public static int[] CellToGrid(int sector, string cell)
    {
        int minX = int.MaxValue, maxZ = int.MinValue;
        foreach (var t in tiles.Values)
            if (t.Sector == sector) { minX = Math.Min(minX, t.X); maxZ = Math.Max(maxZ, t.Z); }
        return new[] { minX + (char.ToUpper(cell[0]) - 'A'), maxZ - (int.Parse(cell.Substring(1)) - 1) };
    }

    public static double[] CellPolygonToWorld(int sector, string cell, double[] local)
    {
        var g = CellToGrid(sector, cell);
        var w = new double[local.Length];
        for (int i = 0; i < local.Length; i += 2)
        {
            w[i] = Origin + g[0] * TileSize + local[i];
            w[i + 1] = Origin + g[1] * TileSize + local[i + 1];
        }
        return w;
    }

    public static int RaiseOutside(int sector, double[] lineA, double[] lineB, float minRaise, float maxRaise, float wavelength,
        float fade, float edgeFade, float rampFullX, float rampZeroX, int seed)
    {
        var poly = new double[lineA.Length + lineB.Length];
        Array.Copy(lineA, poly, lineA.Length);
        for (int i = 0; i < lineB.Length; i += 2)
        {
            poly[lineA.Length + i] = lineB[lineB.Length - 2 - i];
            poly[lineA.Length + i + 1] = lineB[lineB.Length - 1 - i];
        }
        int changed = 0;
        foreach (var t in tiles.Values)
        {
            if (t.Sector != sector) continue;
            var h = H(t);
            for (int r = 0; r < Res; r++)
            for (int c = 0; c < Res; c++)
            {
                float x = WX(t, c), z = WZ(t, r);
                bool outside = !Inside(poly, x, z);
                float amount = minRaise + (maxRaise - minRaise) * Smooth((Perlin(x / wavelength, z / wavelength, seed) + 1f) * 0.5f);
                float ramp = x < rampZeroX ? Smooth((rampZeroX - x) / (rampZeroX - rampFullX)) : 0f;
                float w = outside ? Math.Max(ramp, Smooth(Math.Min(PolyLineDist(lineA, x, z), PolyLineDist(lineB, x, z)) / fade)) : ramp;
                w *= Smooth(ForeignDist(sector, x, z) / edgeFade);
                if (w <= 0f) continue;
                h[r, c] += amount * w;
                t.Dirty = true;
                changed++;
            }
        }
        return changed;
    }

    static float PolyLineDist(double[] p, float x, float z)
    {
        float best = float.MaxValue;
        for (int i = 0; i + 3 < p.Length; i += 2)
            best = Math.Min(best, SegDist(x, z, (float)p[i], (float)p[i + 1], (float)p[i + 2], (float)p[i + 3]));
        return best;
    }

    public static void FlattenRoad(int sector, float inner, float outer, float edgeFade)
    {
        foreach (var t in tiles.Values)
        {
            if (t.Sector != sector) continue;
            var h = H(t);
            for (int r = 0; r < Res; r++)
            for (int c = 0; c < Res; c++)
            {
                float x = WX(t, c), z = WZ(t, r);
                float y, d = RoadDistHeight(x, z, out y);
                float w = 1f - Smooth((d - inner) / (outer - inner));
                w *= Smooth(ForeignDist(sector, x, z) / edgeFade);
                if (w <= 0f) continue;
                h[r, c] += (y - h[r, c]) * w;
                t.Dirty = true;
            }
        }
    }

    static float RoadDistHeight(float x, float z, out float y)
    {
        float best = float.MaxValue;
        y = 0f;
        for (int i = 1; i < road.Count; i++)
        {
            float[] a = road[i - 1], b = road[i];
            float vx = b[0] - a[0], vz = b[1] - a[1];
            float l = vx * vx + vz * vz;
            float k = l > 0 ? Math.Max(0f, Math.Min(1f, ((x - a[0]) * vx + (z - a[1]) * vz) / l)) : 0f;
            float dx = a[0] + vx * k - x, dz = a[1] + vz * k - z;
            float d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < best) { best = d; y = a[2] + (b[2] - a[2]) * k; }
        }
        return best;
    }

    public static float RoadHeightNear(double[] poly)
    {
        float best = float.MaxValue, y = float.NaN;
        foreach (var p in road)
        {
            float d = Inside(poly, p[0], p[1]) ? 0f : PolyDist(poly, p[0], p[1]);
            if (d < best) { best = d; y = p[2]; }
        }
        return y;
    }

    public static float SampleHeight(float x, float z)
    {
        foreach (var t in tiles.Values)
        {
            float x0 = Origin + t.X * TileSize, z0 = Origin + t.Z * TileSize;
            if (x < x0 || x > x0 + TileSize || z < z0 || z > z0 + TileSize) continue;
            int c = (int)Math.Round((x - x0) / TileSize * (Res - 1)), r = (int)Math.Round((z - z0) / TileSize * (Res - 1));
            return H(t)[r, c];
        }
        return float.NaN;
    }

    public static float Flatten(double[] poly, float falloff, float roadKeep)
    {
        return Flatten(poly, falloff, roadKeep, float.NaN);
    }

    public static float Flatten(double[] poly, float falloff, float roadKeep, float level)
    {
        var vals = new List<float>();
        foreach (var t in tiles.Values)
        {
            var h = H(t);
            for (int r = 0; r < Res; r++)
            for (int c = 0; c < Res; c++)
                if (Inside(poly, WX(t, c), WZ(t, r))) vals.Add(h[r, c]);
        }
        if (vals.Count == 0) return float.NaN;
        vals.Sort();
        float target = float.IsNaN(level) ? vals[vals.Count / 2] : level;

        foreach (var t in tiles.Values)
        {
            var h = H(t);
            for (int r = 0; r < Res; r++)
            for (int c = 0; c < Res; c++)
            {
                float x = WX(t, c), z = WZ(t, r);
                float d = Inside(poly, x, z) ? 0f : PolyDist(poly, x, z);
                if (d >= falloff) continue;
                float w = 1f - Smooth(d / falloff);
                w *= Smooth(RoadDist(x, z) / roadKeep);
                if (w <= 0f) continue;
                h[r, c] += (target - h[r, c]) * w;
                t.Dirty = true;
            }
        }
        return target;
    }

    public static void Roughen(int sector, float amplitude, float wavelength, float roadInner, float roadOuter, float edgeFade, int seed)
    {
        foreach (var t in tiles.Values)
        {
            if (t.Sector != sector) continue;
            var h = H(t);
            for (int r = 0; r < Res; r++)
            for (int c = 0; c < Res; c++)
            {
                float x = WX(t, c), z = WZ(t, r);
                float w = Smooth((RoadDist(x, z) - roadInner) / (roadOuter - roadInner));
                w *= Smooth(ForeignDist(sector, x, z) / edgeFade);
                if (w <= 0f) continue;
                h[r, c] += amplitude * Ridged(x / wavelength, z / wavelength, seed) * w;
                t.Dirty = true;
            }
        }
    }

    static float Ridged(float x, float z, int seed)
    {
        float sum = 0f, amp = 1f, norm = 0f, f = 1f;
        for (int o = 0; o < 4; o++)
        {
            float n = 1f - Math.Abs(Perlin(x * f, z * f, seed + o * 131));
            sum += n * n * amp;
            norm += amp;
            amp *= 0.5f;
            f *= 2.1f;
        }
        return sum / norm - 0.45f;
    }

    static float Perlin(float x, float z, int seed)
    {
        int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
        float fx = x - x0, fz = z - z0;
        float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fz * fz * fz * (fz * (fz * 6 - 15) + 10);
        float a = Grad(x0, z0, seed, fx, fz), b = Grad(x0 + 1, z0, seed, fx - 1, fz);
        float c = Grad(x0, z0 + 1, seed, fx, fz - 1), d = Grad(x0 + 1, z0 + 1, seed, fx - 1, fz - 1);
        return (a + (b - a) * u + (c - a + (a - b + d - c) * u) * v) * 1.4f;
    }

    static float Grad(int ix, int iz, int seed, float dx, float dz)
    {
        uint h = (uint)(ix * 374761393 + iz * 668265263 + seed * 144665);
        h = (h ^ (h >> 13)) * 1274126177u;
        h ^= h >> 16;
        double ang = (h & 0xFFFF) / 65536.0 * Math.PI * 2;
        return (float)(Math.Cos(ang) * dx + Math.Sin(ang) * dz);
    }

    static float ForeignDist(int sector, float x, float z)
    {
        int gx = (int)Math.Floor((x - Origin) / TileSize), gz = (int)Math.Floor((z - Origin) / TileSize);
        float best = float.MaxValue;
        for (int dx = -2; dx <= 2; dx++)
        for (int dz = -2; dz <= 2; dz++)
        {
            Tile t;
            if (!tiles.TryGetValue((gx + dx) + "_" + (gz + dz), out t) || t.Sector == sector) continue;
            float x0 = Origin + t.X * TileSize, z0 = Origin + t.Z * TileSize;
            float ex = Math.Max(0f, Math.Max(x0 - x, x - (x0 + TileSize)));
            float ez = Math.Max(0f, Math.Max(z0 - z, z - (z0 + TileSize)));
            best = Math.Min(best, (float)Math.Sqrt(ex * ex + ez * ez));
        }
        return best;
    }

    static float RoadDist(float x, float z)
    {
        float best = float.MaxValue;
        for (int i = 1; i < road.Count; i++)
            best = Math.Min(best, SegDist(x, z, road[i - 1][0], road[i - 1][1], road[i][0], road[i][1]));
        return best;
    }

    static float PolyDist(double[] p, float x, float z)
    {
        float best = float.MaxValue;
        int n = p.Length / 2;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            best = Math.Min(best, SegDist(x, z, (float)p[i * 2], (float)p[i * 2 + 1], (float)p[j * 2], (float)p[j * 2 + 1]));
        }
        return best;
    }

    static float SegDist(float px, float pz, float ax, float az, float bx, float bz)
    {
        float vx = bx - ax, vz = bz - az;
        float l = vx * vx + vz * vz;
        float t = l > 0 ? Math.Max(0f, Math.Min(1f, ((px - ax) * vx + (pz - az) * vz) / l)) : 0f;
        float dx = ax + vx * t - px, dz = az + vz * t - pz;
        return (float)Math.Sqrt(dx * dx + dz * dz);
    }

    static bool Inside(double[] p, double x, double z)
    {
        bool c = false;
        int n = p.Length / 2;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            double xi = p[i * 2], zi = p[i * 2 + 1], xj = p[j * 2], zj = p[j * 2 + 1];
            if ((zi > z) != (zj > z) && x < (xj - xi) * (z - zi) / (zj - zi) + xi) c = !c;
        }
        return c;
    }

    static float Smooth(float t)
    {
        t = Math.Max(0f, Math.Min(1f, t));
        return t * t * (3f - 2f * t);
    }
}
