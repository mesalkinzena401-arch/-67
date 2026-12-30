using System.Collections.Generic;
using UnityEngine;

namespace P67
{
    /// <summary>Объём внутри здания: тише дождь, темнее воздух.</summary>
    public class IndoorZone : MonoBehaviour
    {
        public static readonly List<IndoorZone> All = new List<IndoorZone>();
        public Vector3 size = Vector3.one;
        public string sector;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public bool Contains(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            return Mathf.Abs(l.x) < size.x * 0.5f && Mathf.Abs(l.y) < size.y * 0.5f && Mathf.Abs(l.z) < size.z * 0.5f;
        }

        public static IndoorZone At(Vector3 p)
        {
            foreach (var z in All) if (z.Contains(p)) return z;
            return null;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
