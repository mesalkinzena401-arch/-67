using System.Collections.Generic;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Форма острова. Чистая математика: высота, тропы, площадки.</summary>
    public static class IslandShape
    {
        public const float Size = 600f, MinY = -14f, MaxY = 50f;

        public struct Pad { public float x, z, hw, hd, y, blend; }
        public static readonly Pad[] Pads =
        {
            new Pad { x = 0, z = 0, hw = 25, hd = 20, y = 11f, blend = 16 },
            new Pad { x = -150, z = 25, hw = 23, hd = 20, y = 10f, blend = 16 },
            new Pad { x = 10, z = 165, hw = 19, hd = 19, y = 25f, blend = 16 },
            new Pad { x = 196, z = 8, hw = 9, hd = 9, y = 17f, blend = 14 },
            new Pad { x = -70, z = -66, hw = 6, hd = 6, y = 9f, blend = 9 },
            new Pad { x = -88, z = -78, hw = 6, hd = 6, y = 9.5f, blend = 9 },
            new Pad { x = -84, z = -54, hw = 6, hd = 6, y = 10f, blend = 9 },
            new Pad { x = 80, z = 96, hw = 13, hd = 11, y = 17f, blend = 14 },
            new Pad { x = 0, z = -203, hw = 7, hd = 4, y = 1.75f, blend = 10 },
            new Pad { x = 34, z = -217, hw = 5, hd = 5, y = 1.25f, blend = 8 },
        };

        public static readonly Vector2[][] Paths =
        {
            new[] { new Vector2(0, -203), new Vector2(4, -170), new Vector2(-12, -130), new Vector2(-10, -85), new Vector2(2, -45), new Vector2(0, -17) },
            new[] { new Vector2(0, -20), new Vector2(-40, -26), new Vector2(-90, -14), new Vector2(-130, -12), new Vector2(-151.5f, 7) },
            new[] { new Vector2(0, -20), new Vector2(30, -24), new Vector2(44, 10), new Vector2(50, 60), new Vector2(34, 105), new Vector2(12, 128), new Vector2(8.5f, 148) },
            new[] { new Vector2(44, 10), new Vector2(90, 18), new Vector2(140, 4), new Vector2(188, 2) },
            new[] { new Vector2(188, 2), new Vector2(182, -50), new Vector2(150, -105), new Vector2(95, -150), new Vector2(40, -185), new Vector2(34, -214) },
            new[] { new Vector2(34, -214), new Vector2(18, -204), new Vector2(0, -203) },
            new[] { new Vector2(-10, -85), new Vector2(-40, -78), new Vector2(-70, -73), new Vector2(-79, -66), new Vector2(-84, -60) },
            new[] { new Vector2(-79, -66), new Vector2(-88, -72) },
            new[] { new Vector2(50, 60), new Vector2(68, 82), new Vector2(80, 88) },
            new[] { new Vector2(-151.5f, 7), new Vector2(-178, 6), new Vector2(-180, 50), new Vector2(-130, 66), new Vector2(-75, 80), new Vector2(-30, 108), new Vector2(12, 128) },
        };

        struct PathPoint { public Vector2 p; public float y; }
        static List<PathPoint> points;
        static List<PathPoint>[,] buckets;

        static float Hash(int x, int z)
        {
            unchecked
            {
                uint n = (uint)(x * 374761393 + z * 668265263);
                n = (n ^ (n >> 13)) * 1274126177u;
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }
        }

        public static float Value(float x, float z)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float fx = x - ix, fz = z - iz;
            fx = fx * fx * (3f - 2f * fx); fz = fz * fz * (3f - 2f * fz);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iz), Hash(ix + 1, iz), fx), Mathf.Lerp(Hash(ix, iz + 1), Hash(ix + 1, iz + 1), fx), fz) * 2f - 1f;
        }

        public static float Fbm(float x, float z, int oct)
        {
            float s = 0f, a = 1f, n = 0f;
            for (int i = 0; i < oct; i++) { s += Value(x + i * 17.3f, z - i * 9.1f) * a; n += a; a *= 0.5f; x *= 2.03f; z *= 2.03f; }
            return s / n;
        }

        static float S(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        /// <summary>1 там, где пологий пляж (юг).</summary>
        public static float Beach(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z) + 0.01f;
            return S(0.80f, 0.95f, -z / r);
        }

        /// <summary>Расстояние от берега: больше нуля на суше.</summary>
        public static float Coast(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z), a = Mathf.Atan2(z, x), b = Beach(x, z);
            float R = 228f + (1f - b) * (14f * Mathf.Sin(3f * a + 1f) + 9f * Mathf.Sin(5f * a + 0.5f) + 9f * Fbm(x * 0.03f, z * 0.03f, 3));
            return R - r;
        }

        static float Base(float x, float z)
        {
            float d = Coast(x, z), b = Beach(x, z);
            float plateau = 10f + 5.5f * Fbm(x * 0.012f + 5f, z * 0.012f, 3) + 14.5f * S(45f, 150f, z) + 7f * S(110f, 200f, x) * S(-120f, 0f, z);
            float swamp = 1f - S(18f, 38f, new Vector2(x + 72f, z - 78f).magnitude);
            plateau = Mathf.Lerp(plateau, 11.4f, swamp) - 0.35f * S(16f, 10f, new Vector2(x + 72f, z - 78f).magnitude);
            float cliff = Mathf.Lerp(MinY + 2f, plateau, S(-9f, 7f, d)) + 1.6f * Fbm(x * 0.12f, z * 0.12f, 3) * S(30f, 0f, Mathf.Abs(d));
            float beach = Mathf.Min(plateau, d > 0f ? d * 0.07f + 0.0011f * d * d : Mathf.Max(MinY + 2f, d * 0.10f));
            return Mathf.Lerp(cliff, beach, b);
        }

        static float WithPads(float x, float z, float y)
        {
            foreach (var p in Pads)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - p.x) - p.hw), dz = Mathf.Max(0f, Mathf.Abs(z - p.z) - p.hd);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d < p.blend) y = Mathf.Lerp(p.y, y, S(0f, p.blend, d));
            }
            return y;
        }

        static void Prepare()
        {
            if (points != null) return;
            points = new List<PathPoint>();
            foreach (var path in Paths)
            {
                var ps = new List<Vector2>();
                for (int i = 0; i + 1 < path.Length; i++)
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt((path[i + 1] - path[i]).magnitude / 2f));
                    for (int k = 0; k < n; k++)
                    {
                        // сглаженная кривая через контрольные точки
                        var a = path[Mathf.Max(0, i - 1)]; var b = path[i]; var c = path[i + 1]; var d = path[Mathf.Min(path.Length - 1, i + 2)];
                        float t = k / (float)n;
                        ps.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                    }
                }
                ps.Add(path[path.Length - 1]);
                var h = new float[ps.Count];
                for (int i = 0; i < h.Length; i++) h[i] = Mathf.Max(1.2f, WithPads(ps[i].x, ps[i].y, Base(ps[i].x, ps[i].y)));
                for (int it = 0; it < 60; it++)
                {
                    var q = (float[])h.Clone();
                    for (int i = 1; i + 1 < h.Length; i++) h[i] = (q[i - 1] + q[i] * 2f + q[i + 1]) * 0.25f;
                }
                for (int i = 0; i < h.Length; i++) points.Add(new PathPoint { p = ps[i], y = h[i] });
            }
            buckets = new List<PathPoint>[31, 31];
            foreach (var p in points)
            {
                int bx = Mathf.Clamp(Mathf.FloorToInt((p.p.x + 310f) / 20f), 0, 30), bz = Mathf.Clamp(Mathf.FloorToInt((p.p.y + 310f) / 20f), 0, 30);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                    {
                        int a = bx + i, b = bz + j;
                        if (a < 0 || b < 0 || a > 30 || b > 30) continue;
                        (buckets[a, b] ??= new List<PathPoint>()).Add(p);
                    }
            }
        }

        /// <summary>Расстояние до ближайшей тропы и её высота.</summary>
        public static float PathDistance(float x, float z, out float y)
        {
            Prepare();
            y = 0f;
            int bx = Mathf.Clamp(Mathf.FloorToInt((x + 310f) / 20f), 0, 30), bz = Mathf.Clamp(Mathf.FloorToInt((z + 310f) / 20f), 0, 30);
            var l = buckets[bx, bz];
            if (l == null) return 99f;
            float best = 1e9f, w = 0f, sum = 0f;
            foreach (var p in l)
            {
                float d = (p.p.x - x) * (p.p.x - x) + (p.p.y - z) * (p.p.y - z);
                if (d < best) best = d;
                float k = 1f / (d * d + 0.5f);
                w += k; sum += k * p.y;
            }
            y = sum / w;
            return Mathf.Sqrt(best);
        }

        public static float PadDistance(float x, float z)
        {
            float best = 999f;
            foreach (var p in Pads)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - p.x) - p.hw), dz = Mathf.Max(0f, Mathf.Abs(z - p.z) - p.hd);
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }
            return best;
        }

        public static float Height(float x, float z)
        {
            float y = WithPads(x, z, Base(x, z));
            float d = PathDistance(x, z, out float py);
            if (d < 11f) y = Mathf.Lerp(py, y, S(2.2f, 11f, d));
            // площадки важнее троп
            foreach (var p in Pads)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x - p.x) - p.hw), dz = Mathf.Max(0f, Mathf.Abs(z - p.z) - p.hd);
                float e = Mathf.Sqrt(dx * dx + dz * dz);
                if (e < 3f) y = Mathf.Lerp(p.y, y, S(0f, 3f, e));
            }
            // котлован под подвал форта
            float bxz = Mathf.Max(Mathf.Abs(x - 10f) - 12.6f, Mathf.Abs(z - 165f) - 12.6f + 0.0f);
            if (bxz < 1.2f) y = Mathf.Lerp(25f - 4.35f, y, S(0f, 1.2f, bxz));
            return y;
        }
    }
}
