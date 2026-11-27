using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;

public static class SectorMap
{
    const int Res = 65;
    const int Px = 4;
    const int TilePx = (Res - 1) * Px;
    const float TileSize = 200f;
    const float Height = 250f;
    const int Margin = 40;

    class Tile { public string Name; public int X, Z, Sector; public float[,] H; }

    static bool gray;
    static float lo, hi;

    public static void RenderGray(string output, int sector, string outPng)
    {
        gray = true;
        try { Render(output, sector, outPng); } finally { gray = false; }
    }

    public static void RenderCell(string output, int sector, string cell, string outPng)
    {
        const int S = 12;
        const int Size = (Res - 1) * S;
        var tiles = new List<Tile>();
        var lines = File.ReadAllLines(Path.Combine(output, "manifest.csv"));
        for (int i = 1; i < lines.Length; i++)
        {
            var c = lines[i].Split(',');
            tiles.Add(new Tile { Name = c[1], X = int.Parse(c[2]), Z = int.Parse(c[3]), Sector = int.Parse(c[6]) });
        }
        int minX = int.MaxValue, maxZ = int.MinValue;
        foreach (var t in tiles)
            if (t.Sector == sector) { minX = Math.Min(minX, t.X); maxZ = Math.Max(maxZ, t.Z); }

        int gx = minX + (char.ToUpper(cell[0]) - 'A');
        int gz = maxZ - (int.Parse(cell.Substring(1)) - 1);
        Tile tile = tiles.Find(t => t.X == gx && t.Z == gz);
        var h = Load(Path.Combine(output, "tiles", tile.Name + ".raw"));
        float l = float.MaxValue, u = float.MinValue;
        foreach (var v in h) { l = Math.Min(l, v); u = Math.Max(u, v); }
        if (u - l < 0.01f) u = l + 0.01f;

        var bmp = new Bitmap(Size + Margin * 2, Size + Margin * 2);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(24, 24, 28));
            for (int py = 0; py < Size; py++)
            for (int px = 0; px < Size; px++)
            {
                float v = Sample(h, (Res - 1) - py / (float)S, px / (float)S);
                int gv = Clamp((v - l) / (u - l) * 255f);
                bmp.SetPixel(Margin + px, Margin + py, Color.FromArgb(gv, gv, gv));
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.SetClip(new Rectangle(Margin, Margin, Size, Size));
            var roadPen = new Pen(Color.FromArgb(230, 255, 200, 60), 3f);
            float ox = -4400f + gx * TileSize, oz = -4400f + gz * TileSize;
            PointF? prev = null;
            foreach (var ln in File.ReadAllLines(Path.Combine(output, "road.csv")))
            {
                var c = ln.Split(',');
                float wx;
                if (!float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out wx)) continue;
                float wz = float.Parse(c[3], CultureInfo.InvariantCulture);
                var p = new PointF(Margin + (wx - ox) / TileSize * Size, Margin + (1f - (wz - oz) / TileSize) * Size);
                if (prev.HasValue) g.DrawLine(roadPen, prev.Value, p);
                prev = p;
            }
            g.ResetClip();

            var font = new Font("Segoe UI", 14, FontStyle.Bold);
            var small = new Font("Segoe UI", 10);
            var label = new SolidBrush(Color.White);
            g.DrawRectangle(new Pen(Color.FromArgb(200, 255, 255, 255), 2f), Margin, Margin, Size, Size);
            g.DrawString(cell.ToUpper() + "  S" + tile.Sector + "  " + tile.Name, font, label, Margin, 8);
            g.DrawString("N", font, label, bmp.Width - Margin + 8, 8);
            g.DrawString(string.Format(CultureInfo.InvariantCulture, "black {0:0.0} m  white {1:0.0} m", l, u), small, label, Margin, Margin + Size + 10);
        }
        bmp.Save(outPng, System.Drawing.Imaging.ImageFormat.Png);
    }

    public static void Render(string output, int sector, string outPng)
    {
        var tiles = new Dictionary<string, Tile>();
        var lines = File.ReadAllLines(Path.Combine(output, "manifest.csv"));
        for (int i = 1; i < lines.Length; i++)
        {
            var c = lines[i].Split(',');
            var t = new Tile { Name = c[1], X = int.Parse(c[2]), Z = int.Parse(c[3]), Sector = int.Parse(c[6]) };
            tiles[t.X + "_" + t.Z] = t;
        }

        int minX = int.MaxValue, maxX = int.MinValue, minZ = int.MaxValue, maxZ = int.MinValue;
        foreach (var t in tiles.Values)
        {
            if (t.Sector != sector) continue;
            minX = Math.Min(minX, t.X); maxX = Math.Max(maxX, t.X);
            minZ = Math.Min(minZ, t.Z); maxZ = Math.Max(maxZ, t.Z);
        }

        lo = float.MaxValue; hi = float.MinValue;
        for (int gx = minX; gx <= maxX; gx++)
        for (int gz = minZ; gz <= maxZ; gz++)
        {
            Tile t;
            if (!tiles.TryGetValue(gx + "_" + gz, out t)) continue;
            t.H = Load(Path.Combine(output, "tiles", t.Name + ".raw"));
            foreach (var v in t.H) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        }
        if (hi - lo < 0.01f) hi = lo + 0.01f;

        int cols = maxX - minX + 1, rows = maxZ - minZ + 1;
        var bmp = new Bitmap(cols * TilePx + Margin * 2, rows * TilePx + Margin * 2 + (gray ? 24 : 0));
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.FromArgb(24, 24, 28));
            g.SmoothingMode = SmoothingMode.AntiAlias;

            for (int gx = minX; gx <= maxX; gx++)
            for (int gz = minZ; gz <= maxZ; gz++)
            {
                Tile t;
                if (!tiles.TryGetValue(gx + "_" + gz, out t)) continue;
                int ox = Margin + (gx - minX) * TilePx;
                int oy = Margin + (maxZ - gz) * TilePx;
                DrawTile(bmp, t.H, ox, oy, t.Sector == sector);
            }

            var roadPen = new Pen(Color.FromArgb(230, 255, 200, 60), 3f);
            PointF? prev = null;
            foreach (var l in File.ReadAllLines(Path.Combine(output, "road.csv")))
            {
                var c = l.Split(',');
                float wx, wz;
                if (!float.TryParse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture, out wx)) continue;
                wz = float.Parse(c[3], CultureInfo.InvariantCulture);
                var p = ToPx(wx, wz, minX, maxZ);
                if (prev.HasValue) g.DrawLine(roadPen, prev.Value, p);
                prev = p;
            }

            var gridPen = new Pen(Color.FromArgb(200, 255, 255, 255), 2f);
            var font = new Font("Segoe UI", 16, FontStyle.Bold);
            var small = new Font("Segoe UI", 10);
            var label = new SolidBrush(Color.White);
            var shadow = new SolidBrush(Color.FromArgb(180, 0, 0, 0));
            for (int i = 0; i <= cols; i++)
                g.DrawLine(gridPen, Margin + i * TilePx, Margin, Margin + i * TilePx, Margin + rows * TilePx);
            for (int j = 0; j <= rows; j++)
                g.DrawLine(gridPen, Margin, Margin + j * TilePx, Margin + cols * TilePx, Margin + j * TilePx);

            for (int i = 0; i < cols; i++)
            {
                string s = ((char)('A' + i)).ToString();
                g.DrawString(s, font, label, Margin + i * TilePx + TilePx / 2 - 8, 6);
                g.DrawString(s, font, label, Margin + i * TilePx + TilePx / 2 - 8, Margin + rows * TilePx + 6);
            }
            for (int j = 0; j < rows; j++)
            {
                string s = (j + 1).ToString();
                g.DrawString(s, font, label, 6, Margin + j * TilePx + TilePx / 2 - 12);
                g.DrawString(s, font, label, Margin + cols * TilePx + 6, Margin + j * TilePx + TilePx / 2 - 12);
            }

            for (int i = 0; i < cols; i++)
            for (int j = 0; j < rows; j++)
            {
                string cell = ((char)('A' + i)).ToString() + (j + 1);
                Tile t;
                bool has = tiles.TryGetValue((minX + i) + "_" + (maxZ - j), out t);
                string text = cell + (has ? "  S" + t.Sector : "");
                float x = Margin + i * TilePx + 6, y = Margin + j * TilePx + 4;
                g.DrawString(text, small, shadow, x + 1, y + 1);
                g.DrawString(text, small, label, x, y);
            }

            g.DrawString("N", font, label, bmp.Width - Margin + 4, 6);
            if (gray) g.DrawString(string.Format(CultureInfo.InvariantCulture, "black {0:0.0} m  white {1:0.0} m", lo, hi), small, label, Margin, Margin * 2 + rows * TilePx);
        }

        bmp.Save(outPng, System.Drawing.Imaging.ImageFormat.Png);
    }

    static PointF ToPx(float wx, float wz, int minX, int maxZ)
    {
        float ox = -4400f, oz = -4400f;
        float fx = (wx - ox) / TileSize - minX;
        float fz = (maxZ + 1) - (wz - oz) / TileSize;
        return new PointF(Margin + fx * TilePx, Margin + fz * TilePx);
    }

    static float[,] Load(string path)
    {
        var b = File.ReadAllBytes(path);
        var h = new float[Res, Res];
        for (int r = 0; r < Res; r++)
        for (int c = 0; c < Res; c++)
            h[r, c] = BitConverter.ToUInt16(b, (r * Res + c) * 2) / 65535f * Height;
        return h;
    }

    static void DrawTile(Bitmap bmp, float[,] h, int ox, int oy, bool active)
    {
        float step = TileSize / (Res - 1);
        for (int py = 0; py < TilePx; py++)
        for (int px = 0; px < TilePx; px++)
        {
            float fc = px / (float)Px, fr = (Res - 1) - py / (float)Px;
            float v = Sample(h, fr, fc);
            float dx = (Sample(h, fr, Math.Min(fc + 1, Res - 1)) - Sample(h, fr, Math.Max(fc - 1, 0))) / (2 * step);
            float dz = (Sample(h, Math.Min(fr + 1, Res - 1), fc) - Sample(h, Math.Max(fr - 1, 0), fc)) / (2 * step);
            float nx = -dx, ny = 1f, nz = -dz;
            float len = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            float shade = Math.Max(0.25f, (nx * -0.55f + ny * 0.7f + nz * 0.45f) / len);
            Color baseCol = HeightColor(v);
            float k = active ? 1f : 0.45f;
            if (gray)
            {
                int gv = Clamp((v - lo) / (hi - lo) * 255f * (active ? 1f : 0.6f));
                bmp.SetPixel(ox + px, oy + py, Color.FromArgb(gv, gv, gv));
                continue;
            }
            int r = Clamp(baseCol.R * shade * k), gg = Clamp(baseCol.G * shade * k), bb = Clamp(baseCol.B * shade * k);
            bmp.SetPixel(ox + px, oy + py, Color.FromArgb(r, gg, bb));
        }
    }

    static float Sample(float[,] h, float r, float c)
    {
        int r0 = (int)Math.Floor(r), c0 = (int)Math.Floor(c);
        int r1 = Math.Min(r0 + 1, Res - 1), c1 = Math.Min(c0 + 1, Res - 1);
        float tr = r - r0, tc = c - c0;
        float a = h[r0, c0] + (h[r0, c1] - h[r0, c0]) * tc;
        float b = h[r1, c0] + (h[r1, c1] - h[r1, c0]) * tc;
        return a + (b - a) * tr;
    }

    static Color HeightColor(float y)
    {
        float t = Math.Min(1f, y / 180f);
        Color[] stops = { Color.FromArgb(70, 110, 60), Color.FromArgb(120, 140, 70), Color.FromArgb(150, 120, 80), Color.FromArgb(200, 190, 180) };
        float s = t * (stops.Length - 1);
        int i = Math.Min((int)s, stops.Length - 2);
        float f = s - i;
        return Color.FromArgb(
            (int)(stops[i].R + (stops[i + 1].R - stops[i].R) * f),
            (int)(stops[i].G + (stops[i + 1].G - stops[i].G) * f),
            (int)(stops[i].B + (stops[i + 1].B - stops[i].B) * f));
    }

    static int Clamp(float v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }
}
