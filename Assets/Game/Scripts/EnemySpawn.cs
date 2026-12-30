using UnityEngine;

namespace P67
{
    public enum EnemyKind { Whisperer, Bandaged, Blind, Nurse, Warden, Crawler, Tall, Woman, Doctor }

    /// <summary>Место появления врага. Враг живёт только на указанных этапах игры.</summary>
    public class EnemySpawn : MonoBehaviour
    {
        public GameObject prefab;
        public EnemyKind kind;
        [Tooltip("Не нападает: только бормочет и даёт подсказки")] public bool passive;
        [Tooltip("Сразу идёт по следу игрока")] public bool hunting;
        public int stageMin;
        public int stageMax = 9;
        public bool onBoat;
        public Transform[] patrol;
        public string[] lines;

        [System.NonSerialized] public Enemy enemy;

        public Enemy Spawn()
        {
            if (enemy != null || prefab == null) return enemy;
            var go = Instantiate(prefab, transform.position, transform.rotation);
            go.name = kind + (passive ? "_passive" : "");
            enemy = go.AddComponent<Enemy>();
            enemy.Init(this);
            return enemy;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = passive ? Color.cyan : Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.5f);
        }
    }
}
