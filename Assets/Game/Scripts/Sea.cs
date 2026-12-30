using UnityEngine;

namespace P67
{
    /// <summary>Сетка моря вокруг камеры. Волны, пену и отражения считает шейдер P67/Sea.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class Sea : MonoBehaviour
    {
        const int N = 180;
        const float Radius = 420f;
        Mesh mesh;

        void Start()
        {
            // Клетки мельче у камеры и крупнее вдали
            float Line(int i) { float u = i / (float)N * 2f - 1f; return Mathf.Sign(u) * (Mathf.Abs(u) * 60f + Mathf.Pow(Mathf.Abs(u), 3f) * (Radius - 60f)); }
            var v = new Vector3[(N + 1) * (N + 1)];
            var t = new int[N * N * 6];
            for (int z = 0, i = 0; z <= N; z++) for (int x = 0; x <= N; x++, i++) v[i] = new Vector3(Line(x), 0f, Line(z));
            for (int z = 0, k = 0; z < N; z++)
                for (int x = 0; x < N; x++)
                {
                    int a = z * (N + 1) + x, b = a + N + 1;
                    t[k++] = a; t[k++] = b; t[k++] = a + 1; t[k++] = a + 1; t[k++] = b; t[k++] = b + 1;
                }
            mesh = new Mesh { name = "Sea", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = v; mesh.triangles = t;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(Radius * 2f, 6f, Radius * 2f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        void LateUpdate()
        {
            var g = Game.I;
            if (g == null || g.player == null) return;
            var c = g.player.cam.transform.position;
            transform.position = new Vector3(Mathf.Round(c.x), transform.position.y, Mathf.Round(c.z));
        }
    }
}
