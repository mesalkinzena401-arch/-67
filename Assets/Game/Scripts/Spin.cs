using UnityEngine;

namespace P67
{
    /// <summary>Вращение луча маяка.</summary>
    public class Spin : MonoBehaviour
    {
        public float degreesPerSecond = 22f;
        void Update() => transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
    }
}
