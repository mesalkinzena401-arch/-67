using System;
using UnityEngine;

namespace P67
{
    /// <summary>Шум, который слышат враги.</summary>
    public static class Noise
    {
        public static event Action<Vector3, float> Made;
        public static void Emit(Vector3 pos, float radius) => Made?.Invoke(pos, radius);
        public static void Clear() => Made = null;
    }
}
