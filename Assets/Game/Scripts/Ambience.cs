using UnityEngine;

namespace P67
{
    /// <summary>Далёкие звуки: плач, стук, стон труб. Раз в полминуты, из случайной стороны.</summary>
    public class Ambience : MonoBehaviour
    {
        static readonly string[] Inside = { "cry", "laugh", "knock", "moan_pipes", "moan_pipes", "slam", "wheels", "mumble1" };
        static readonly string[] Outside = { "moan_pipes", "cry", "scream2", "knock" };
        float next = 18f;

        void Update()
        {
            var g = Game.I;
            if (g == null || g.State != RunState.Playing) return;
            next -= Time.deltaTime;
            if (next > 0f || Sfx.I.ChaseTarget > 0f) return;
            next = Random.Range(17f, 38f);
            var p = g.player.transform.position;
            bool inside = IndoorZone.At(p + Vector3.up) != null;
            var set = inside ? Inside : Outside;
            var d = Random.insideUnitCircle.normalized * Random.Range(12f, 22f);
            Sfx.I.PlayAt(set[Random.Range(0, set.Length)], p + new Vector3(d.x, inside ? Random.Range(-1f, 5f) : 1f, d.y), inside ? 0.75f : 0.5f, 42f, 0.12f);
        }
    }
}
