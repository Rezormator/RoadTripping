using System.Collections.Generic;
using UnityEngine;

namespace RoadTripping.EditorTools.WorldGen
{
    public sealed class Sector01Plan : ISectorPlan
    {
        private const float Length = 1000f;
        private const float RoadHalf = 4.5f;
        private const float Shoulder = 1.5f;
        private const float RoadFalloff = 30f;
        private const float TileMargin = 260f;

        private const float Hub = 180f;
        private const float PadFalloff = 10f;

        private const float Portal = 30f;
        private const float PortalDepth = 9f;
        private const float PortalOpeningHalf = 5f;
        private const float TunnelEnd = -78f;
        private const float TunnelCover = 10.5f;

        private const float HillCenter = -30f;
        private const float HillAlong = 90f;
        private const float HillAcross = 100f;
        private const float HillHeight = 20f;

        private static readonly Vector2[] Control =
        {
            new Vector2(0f, 0f), new Vector2(99f, 20f), new Vector2(194f, 41.6f), new Vector2(289.6f, 74.3f),
            new Vector2(383f, 115.7f), new Vector2(468.6f, 162.2f), new Vector2(552.6f, 217.7f), new Vector2(631.4f, 280.3f),
            new Vector2(704.8f, 349.3f), new Vector2(770.3f, 422.1f), new Vector2(830f, 503.2f),
        };

        private struct Pad
        {
            public float u0, u1, v0, v1;
            public Pad(float u0, float u1, float v0, float v1) { this.u0 = u0; this.u1 = u1; this.v0 = v0; this.v1 = v1; }
        }

        private static readonly Pad[] Pads =
        {
            new Pad(-22f, 42f, RoadHalf, 31f),
            new Pad(-12f, 1f, 30f, 52f),
            new Pad(-22f, 22f, -54f, -RoadHalf),
        };

        private readonly float[] m_PadY;

        public int Index => 1;
        public RoadPath Road { get; }
        public float RoadFromS => TunnelEnd;
        public float RoadToS => Mathf.Min(Length, Road.LastS);

        public Sector01Plan()
        {
            Road = new RoadPath(Control, -TunnelEnd + 30f);
            Road.SetProfile(Ground, 150f, 0.04f);
            Road.SetHeight(Road.FirstS, Portal, Road.Position(Portal).y);
            m_PadY = new float[Pads.Length];
            for (int i = 0; i < Pads.Length; i++)
                m_PadY[i] = Road.Position(Hub + (Pads[i].u0 + Pads[i].u1) * 0.5f).y;
        }

        public HashSet<Vector2Int> Tiles(float tileSize)
        {
            var tiles = new HashSet<Vector2Int>();
            for (float s = TunnelEnd; s <= RoadToS; s += 5f)
            {
                Vector3 p = Road.Position(s);
                int x0 = Mathf.FloorToInt((p.x - TileMargin) / tileSize), x1 = Mathf.FloorToInt((p.x + TileMargin) / tileSize);
                int z0 = Mathf.FloorToInt((p.z - TileMargin) / tileSize), z1 = Mathf.FloorToInt((p.z + TileMargin) / tileSize);
                for (int gx = x0; gx <= x1; gx++)
                for (int gz = z0; gz <= z1; gz++)
                {
                    float dx = Mathf.Max(gx * tileSize - p.x, 0f, p.x - (gx + 1) * tileSize);
                    float dz = Mathf.Max(gz * tileSize - p.z, 0f, p.z - (gz + 1) * tileSize);
                    if (dx * dx + dz * dz < TileMargin * TileMargin)
                        tiles.Add(new Vector2Int(gx, gz));
                }
            }
            return tiles;
        }

        public static float Ground(float x, float z)
        {
            return 20f + 4f * Fbm(x / 700f, z / 700f, 3, 0) + 1.5f * Fbm(x / 180f, z / 180f, 3, 10) + 0.3f * Fbm(x / 40f, z / 40f, 2, 20);
        }

        public float Height(float x, float z)
        {
            Road.Project(x, z, out float s, out float v, out float ry);
            float av = Mathf.Abs(v);
            float h = Ground(x, z);

            float along = Smooth(TunnelEnd - 20f, TunnelEnd, s) * (1f - Smooth(RoadToS, RoadToS + 40f, s));
            float w = (1f - Smooth(RoadHalf + Shoulder, RoadHalf + Shoulder + RoadFalloff, av)) * along;
            h = Mathf.Lerp(h, ry - 0.02f, w);

            float du = (s - HillCenter) / HillAlong, dv = v / HillAcross;
            float r2 = du * du + dv * dv;
            if (r2 < 1f)
            {
                float f = (1f - r2) * (1f - r2);
                float noise = (Mathf.PerlinNoise(x * 0.021f + 31.7f, z * 0.021f + 7.3f) - 0.5f) * 7f;
                h = Mathf.Max(h, ry + (HillHeight + noise) * f);
            }

            float cutFrom = Portal - PortalDepth * 0.5f;
            if (s < cutFrom)
            {
                float c = (1f - Smooth(7f, 18f, av)) * Smooth(TunnelEnd - 25f, TunnelEnd - 5f, s);
                h = Mathf.Max(h, Mathf.Lerp(h, ry + TunnelCover, c));
            }
            else if (s < Portal + 120f && h > ry)
            {
                h = Mathf.Lerp(h, ry - 0.02f, 1f - Smooth(RoadHalf + 1f, 16f, av));
            }

            for (int i = 0; i < Pads.Length; i++)
            {
                Pad p = Pads[i];
                float ou = Mathf.Max(Mathf.Abs(s - (Hub + (p.u0 + p.u1) * 0.5f)) - (p.u1 - p.u0) * 0.5f, 0f);
                float ov = Mathf.Max(Mathf.Abs(v - (p.v0 + p.v1) * 0.5f) - (p.v1 - p.v0) * 0.5f, 0f);
                float d = Mathf.Sqrt(ou * ou + ov * ov);
                if (d < PadFalloff)
                    h = Mathf.Lerp(h, m_PadY[i] - 0.05f, 1f - Smooth(0f, PadFalloff, d));
            }
            return h;
        }

        public bool IsSolid(float x, float z)
        {
            Road.Project(x, z, out float s, out float v, out _);
            return !(s > Portal - PortalDepth + 1f && s < Portal - 1f && Mathf.Abs(v) < PortalOpeningHalf + 1.6f);
        }

        private static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        private static float Fbm(float x, float z, int octaves, int seed)
        {
            float total = 0f, amp = 1f, freq = 1f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                total += amp * (Mathf.PerlinNoise(x * freq + 137.1f + o * 17.3f + seed * 11.7f, z * freq + 219.4f - o * 9.1f + seed * 5.3f) * 2f - 1f);
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return total / norm;
        }
    }
}
