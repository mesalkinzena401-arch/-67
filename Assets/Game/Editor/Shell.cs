using System.Collections.Generic;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Собирает стены, полы и крыши в одну сетку с развёрткой в метрах.</summary>
    public class Shell
    {
        readonly List<Vector3> v = new List<Vector3>();
        readonly List<Vector3> n = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        readonly Dictionary<string, List<int>> tris = new Dictionary<string, List<int>>();

        public static float Tile(string mat)
        {
            switch (mat)
            {
                case "TileFloor": return 2.4f;
                case "TileWall": return 1.6f;
                case "Brick": return 1.9f;
                case "Wood": return 1.6f;
                case "Roof": return 2.5f;
                case "Rock": return 3.2f;
                default: return 3f;
            }
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, string mat)
        {
            var nn = Vector3.Cross(b - a, c - a).normalized;
            float t = Tile(mat);
            int s = v.Count;
            foreach (var p in new[] { a, b, c, d })
            {
                v.Add(p); n.Add(nn);
                float ax = Mathf.Abs(nn.x), ay = Mathf.Abs(nn.y), az = Mathf.Abs(nn.z);
                uv.Add((ay > ax && ay > az ? new Vector2(p.x, p.z) : ax > az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)) / t);
            }
            if (!tris.TryGetValue(mat, out var l)) tris[mat] = l = new List<int>();
            l.Add(s); l.Add(s + 1); l.Add(s + 2); l.Add(s); l.Add(s + 2); l.Add(s + 3);
        }

        public void Box(Vector3 c, Vector3 size, string mat) => Box(c, size, mat, Quaternion.identity);

        public void Box(Vector3 c, Vector3 size, string mat, Quaternion r)
        {
            var h = size * 0.5f;
            Vector3 P(float x, float y, float z) => c + r * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), mat);
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), mat);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), mat);
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), mat);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), mat);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), mat);
        }

        public void Tube(Vector3 a, float ra, float rb, float height, string mat, int seg = 24, bool cap = true)
        {
            for (int i = 0; i < seg; i++)
            {
                float t0 = i * Mathf.PI * 2f / seg, t1 = (i + 1) * Mathf.PI * 2f / seg;
                var d0 = new Vector3(Mathf.Cos(t0), 0f, Mathf.Sin(t0)); var d1 = new Vector3(Mathf.Cos(t1), 0f, Mathf.Sin(t1));
                var up = Vector3.up * height;
                Quad(a + d1 * ra, a + d1 * rb + up, a + d0 * rb + up, a + d0 * ra, mat);
                if (cap) Quad(a + up, a + up + d0 * rb, a + up + d1 * rb, a + up, mat);
            }
        }

        public Mesh Build(string name, out string[] mats)
        {
            var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
            m.subMeshCount = tris.Count;
            mats = new string[tris.Count];
            int i = 0;
            foreach (var kv in tris) { mats[i] = kv.Key; m.SetTriangles(kv.Value, i++); }
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }
    }
}
