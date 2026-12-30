using UnityEngine;
using UnityEngine.AI;

namespace P67
{
    [DefaultExecutionOrder(-500)]
    public class NavLoader : MonoBehaviour
    {
        public NavMeshData data;
        NavMeshDataInstance instance;

        void OnEnable() { if (data != null) instance = NavMesh.AddNavMeshData(data); }
        void OnDisable() { instance.Remove(); }
    }
}
