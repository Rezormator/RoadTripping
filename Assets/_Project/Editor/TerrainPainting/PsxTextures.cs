using System;
using UnityEngine;

namespace RoadTripping.EditorTools.TerrainPainting
{
    public static class PsxTextures
    {
        public const int Size = 256;
        private const int Area = Size * Size / (64 * 64);
        private static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        public static float TileSize(PaintLayer layer)
        {
            switch (layer)
            {
                case PaintLayer.Gravel: return 12f;
                case PaintLayer.Dirt: return 16f;
                case PaintLayer.Needles: return 16f;
                case PaintLayer.Rock: return 24f;
                default: return 24f;
            }
        }

        public static Texture2D Build(PaintLayer layer, int seed)
        {
            var rng = new System.Random(seed);
            var strokes = new float[Size, Size];
            var stones = new float[Size, Size];
            if (layer == PaintLayer.Gravel)
                ScatterStones(stones, rng);
            if (layer == PaintLayer.GrassMain || layer == PaintLayer.GrassLight || layer == PaintLayer.GrassDark)
                ScatterStrokes(strokes, rng, 420 * Area, false);
            if (layer == PaintLayer.Needles)
                ScatterStrokes(strokes, rng, 110 * Area, true);

            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float n = IsGrass(layer) ? 0.5f + (0.6f * Value(x, y, 8, seed + 1) + 0.4f * Value(x, y, 4, seed + 2) - 0.5f) * 0.7f : Fbm(x, y, seed);
                float g = Hash(x, y, seed + 9);
                Color c;
                switch (layer)
                {
                    case PaintLayer.GrassMain:
                        c = Shade(Mix("#2F3F22", "#56632F", n * 1.2f - 0.1f), 0.85f + g * 0.3f + strokes[x, y] * 0.22f);
                        break;
                    case PaintLayer.GrassLight:
                        c = Shade(Mix("#4E5428", "#7A733C", n * 1.2f - 0.1f), 0.85f + g * 0.3f + strokes[x, y] * 0.2f);
                        break;
                    case PaintLayer.GrassDark:
                        c = Shade(Mix("#1F2C18", "#3C4A26", n * 1.2f - 0.1f), 0.85f + g * 0.3f + strokes[x, y] * 0.22f);
                        break;
                    case PaintLayer.Dirt:
                        c = Shade(Mix("#3A2A1C", "#6B523A", n * 1.3f - 0.15f), 0.8f + g * 0.4f);
                        if (Hash(x, y, seed + 3) > 0.96f) c = Hex("#857059");
                        if (Hash(x, y, seed + 4) > 0.95f) c = Shade(c, 0.6f);
                        break;
                    case PaintLayer.Gravel:
                        float soil = 0.6f * Value(x, y, 8, seed) + 0.4f * Value(x, y, 4, seed + 1);
                        c = Shade(Mix("#4A3F33", "#6B6050", soil * 1.2f - 0.1f), 0.85f + g * 0.3f);
                        if (Value(x, y, 16, seed + 5) > 0.62f) c = Mix(c, Hex("#7D7466"), 0.45f);
                        if (stones[x, y] > 0f) c = Mix("#7E786E", "#B4AEA2", stones[x, y]);
                        break;
                    case PaintLayer.Rock:
                        float strata = Mathf.Sin((y + Value(x, y, 16, seed + 5) * 12f) * 0.55f) * 0.5f + 0.5f;
                        c = Shade(Mix("#3F3E3B", "#77746D", n * 0.6f + strata * 0.4f), 0.82f + g * 0.36f);
                        if (Mathf.Abs(Value(x, y, 16, seed + 6) - 0.5f) < 0.018f) c = Shade(c, 0.7f);
                        break;
                    default:
                        c = Shade(Mix("#2E2016", "#4F3A26", n), 0.85f + g * 0.25f);
                        if (strokes[x, y] != 0f) c = Mix("#5A3C22", "#7A5530", strokes[x, y] * 0.5f + 0.5f);
                        break;
                }
                pixels[(Size - 1 - y) * Size + x] = Quantize(c, x, y);
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        private static void ScatterStones(float[,] stones, System.Random rng)
        {
            for (int i = 0; i < 90 * Area; i++)
            {
                int cx = rng.Next(Size), cy = rng.Next(Size);
                float v = 0.3f + (float)rng.NextDouble() * 0.7f;
                stones[cx, cy] = v;
                if (rng.Next(2) == 0)
                {
                    stones[Wrap(cx + 1), cy] = v * 0.95f;
                    stones[cx, Wrap(cy + 1)] = v * 0.8f;
                }
            }
        }

        private static void ScatterStrokes(float[,] strokes, System.Random rng, int count, bool needles)
        {
            for (int i = 0; i < count; i++)
            {
                int x = rng.Next(Size), y = rng.Next(Size), len = 2 + rng.Next(needles ? 4 : 3);
                int dx = needles ? rng.Next(3) - 1 : (rng.Next(4) == 0 ? rng.Next(2) * 2 - 1 : 0);
                int dy = needles ? (dx == 0 ? 1 : rng.Next(2)) : 1;
                float v = (float)rng.NextDouble() * 2f - 1f;
                for (int k = 0; k < len; k++)
                    strokes[Wrap(x + dx * k), Wrap(y + dy * k)] = v;
            }
        }

        private static bool IsGrass(PaintLayer l) => l == PaintLayer.GrassMain || l == PaintLayer.GrassLight || l == PaintLayer.GrassDark;

        private static int Wrap(int v) => ((v % Size) + Size) % Size;

        private static float Hash(int x, int y, int s)
        {
            x = Wrap(x);
            y = Wrap(y);
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 144665);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        private static float Value(float x, float y, int cell, int s)
        {
            float fx = x / cell, fy = y / cell;
            int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3 - 2 * tx);
            ty = ty * ty * (3 - 2 * ty);
            int p = Size / cell;
            Func<int, int, float> g = (a, b) => Hash((a % p + p) % p * cell, (b % p + p) % p * cell, s);
            float a0 = g(x0, y0) + (g(x0 + 1, y0) - g(x0, y0)) * tx;
            float a1 = g(x0, y0 + 1) + (g(x0 + 1, y0 + 1) - g(x0, y0 + 1)) * tx;
            return a0 + (a1 - a0) * ty;
        }

        private static float Fbm(int x, int y, int s)
        {
            return 0.5f * Value(x, y, 16, s) + 0.3f * Value(x, y, 8, s + 1) + 0.2f * Value(x, y, 4, s + 2);
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }

        private static Color Mix(string a, string b, float t) => Color.Lerp(Hex(a), Hex(b), Mathf.Clamp01(t));

        private static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Mathf.Clamp01(t));

        private static Color Shade(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k));

        private static Color32 Quantize(Color c, int x, int y)
        {
            float d = (Bayer[(y & 3) * 4 + (x & 3)] / 16f - 0.5f) * 8f;
            byte Q(float v) => (byte)(Mathf.Clamp(((int)Mathf.Round(v * 255f + d) >> 3) << 3, 0, 255));
            return new Color32(Q(c.r), Q(c.g), Q(c.b), 255);
        }
    }
}
