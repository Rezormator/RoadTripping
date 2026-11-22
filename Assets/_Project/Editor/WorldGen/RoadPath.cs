using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoadTripping.EditorTools.WorldGen
{
    public sealed class RoadPath
    {
        private readonly Vector2[] m_Points;
        private readonly float[] m_Y;
        private readonly float m_FirstS;

        public float FirstS => m_FirstS;
        public float LastS => m_FirstS + m_Points.Length - 1;

        public RoadPath(IList<Vector2> control, float backExtension)
        {
            var fine = new List<Vector2>();
            for (int i = 0; i < control.Count - 1; i++)
            {
                Vector2 p0 = control[Mathf.Max(i - 1, 0)], p1 = control[i], p2 = control[i + 1], p3 = control[Mathf.Min(i + 2, control.Count - 1)];
                if (i == 0)
                    p0 = 2f * p1 - p2;
                if (i == control.Count - 2)
                    p3 = 2f * p2 - p1;
                int n = Mathf.Max(8, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 0.5f));
                for (int k = 0; k < n; k++)
                    fine.Add(CatmullRom(p0, p1, p2, p3, k / (float)n));
            }
            fine.Add(control[control.Count - 1]);

            Vector2 back = (fine[0] - fine[1]).normalized;
            var resampled = new List<Vector2>();
            int backSteps = Mathf.CeilToInt(backExtension);
            for (int i = backSteps; i > 0; i--)
                resampled.Add(fine[0] + back * i);
            resampled.AddRange(Resample(fine, 1f));

            m_Points = resampled.ToArray();
            m_FirstS = -backSteps;
            m_Y = new float[m_Points.Length];
        }

        public void SetProfile(Func<float, float, float> ground, float sigma, float maxGrade)
        {
            var raw = new float[m_Points.Length];
            for (int i = 0; i < raw.Length; i++)
                raw[i] = ground(m_Points[i].x, m_Points[i].y);

            int radius = Mathf.CeilToInt(sigma * 3f);
            var kernel = new float[radius * 2 + 1];
            float sum = 0f;
            for (int i = -radius; i <= radius; i++)
            {
                kernel[i + radius] = Mathf.Exp(-i * i / (2f * sigma * sigma));
                sum += kernel[i + radius];
            }
            for (int i = 0; i < raw.Length; i++)
            {
                float acc = 0f;
                for (int k = -radius; k <= radius; k++)
                    acc += kernel[k + radius] * raw[Mathf.Clamp(i + k, 0, raw.Length - 1)];
                m_Y[i] = acc / sum;
            }
            for (int i = 1; i < m_Y.Length; i++)
                m_Y[i] = Mathf.Clamp(m_Y[i], m_Y[i - 1] - maxGrade, m_Y[i - 1] + maxGrade);
            for (int i = m_Y.Length - 2; i >= 0; i--)
                m_Y[i] = Mathf.Clamp(m_Y[i], m_Y[i + 1] - maxGrade, m_Y[i + 1] + maxGrade);
        }

        public void SetHeight(float fromS, float toS, float y)
        {
            for (int i = 0; i < m_Points.Length; i++)
            {
                float s = m_FirstS + i;
                if (s >= fromS && s <= toS)
                    m_Y[i] = y;
            }
        }

        public Vector3 Position(float s)
        {
            float f = Mathf.Clamp(s - m_FirstS, 0f, m_Points.Length - 1.001f);
            int i = Mathf.FloorToInt(f);
            float t = f - i;
            Vector2 p = Vector2.Lerp(m_Points[i], m_Points[i + 1], t);
            return new Vector3(p.x, Mathf.Lerp(m_Y[i], m_Y[i + 1], t), p.y);
        }

        public void Frame(float s, out Vector3 pos, out Vector3 tangent, out Vector3 left)
        {
            pos = Position(s);
            Vector3 d = Position(s + 1f) - Position(s - 1f);
            d.y = 0f;
            tangent = d.normalized;
            left = new Vector3(-tangent.z, 0f, tangent.x);
        }

        public Vector3 Place(float s, float v)
        {
            Frame(s, out Vector3 p, out _, out Vector3 l);
            return p + l * v;
        }

        public void Project(float x, float z, out float s, out float v, out float y)
        {
            int best = 0;
            float bd = float.MaxValue;
            for (int i = 0; i < m_Points.Length; i += 8)
            {
                float d = Sq(m_Points[i].x - x) + Sq(m_Points[i].y - z);
                if (d < bd)
                {
                    bd = d;
                    best = i;
                }
            }
            int lo = Mathf.Max(best - 8, 0), hi = Mathf.Min(best + 8, m_Points.Length - 1);
            for (int i = lo; i <= hi; i++)
            {
                float d = Sq(m_Points[i].x - x) + Sq(m_Points[i].y - z);
                if (d < bd)
                {
                    bd = d;
                    best = i;
                }
            }
            int a = Mathf.Max(best - 1, 0), b = Mathf.Min(best + 1, m_Points.Length - 1);
            Vector2 t = (m_Points[b] - m_Points[a]).normalized;
            Vector2 rel = new Vector2(x, z) - m_Points[best];
            s = m_FirstS + best + Vector2.Dot(rel, t);
            v = t.x * rel.y - t.y * rel.x;
            y = Position(s).y;
        }

        public List<Vector3> Knots(float fromS, float toS, float step, float lift)
        {
            var knots = new List<Vector3>();
            for (float s = fromS; s < toS; s += step)
                knots.Add(Position(s) + Vector3.up * lift);
            knots.Add(Position(toS) + Vector3.up * lift);
            return knots;
        }

        private static float Sq(float a) => a * a;

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }

        private static List<Vector2> Resample(List<Vector2> pts, float step)
        {
            var outPts = new List<Vector2> { pts[0] };
            float carry = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i];
                float len = Vector2.Distance(a, b);
                float d = step - carry;
                while (d <= len)
                {
                    outPts.Add(Vector2.Lerp(a, b, d / len));
                    d += step;
                }
                carry = len - (d - step);
            }
            return outPts;
        }
    }
}
