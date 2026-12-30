using System.Collections;
using UnityEngine;

namespace P67
{
    public enum ScareKind { LampsOut, Wheelchair, DoorSlam, Phone, Runner }

    /// <summary>Пугающее событие. Срабатывает один раз, когда игрок входит в область.</summary>
    public class Scare : MonoBehaviour
    {
        public ScareKind kind;
        public Vector3 size = new Vector3(3f, 3f, 3f);
        public int stageMin;
        public Transform target;
        public Vector3 move;
        public GameObject runner;
        [TextArea] public string line;
        bool done;

        void Update()
        {
            var g = Game.I;
            if (done || g == null || g.State != RunState.Playing || g.Data.stage < stageMin) return;
            var l = transform.InverseTransformPoint(g.player.transform.position + Vector3.up);
            if (Mathf.Abs(l.x) > size.x * 0.5f || Mathf.Abs(l.y) > size.y * 0.5f || Mathf.Abs(l.z) > size.z * 0.5f) return;
            done = true;
            StartCoroutine(Run(g));
        }

        IEnumerator Run(Game g)
        {
            switch (kind)
            {
                case ScareKind.LampsOut:
                    foreach (var f in FindObjectsByType<LampFlicker>(FindObjectsInactive.Exclude))
                        if (Vector3.Distance(f.transform.position, transform.position) < 22f) f.darkUntil = Time.time + 5.5f;
                    Sfx.I.PlayAt("switch", transform.position + Vector3.up * 2f, 1f, 40f);
                    yield return new WaitForSeconds(1.6f);
                    Sfx.I.PlayAt("laugh", transform.position + transform.forward * 9f, 0.9f, 35f);
                    break;
                case ScareKind.Wheelchair:
                    Sfx.I.PlayAt("wheels", target.position, 1f, 30f);
                    var a = target.position;
                    var r = target.rotation;
                    for (float t = 0f; t < 1f; t += Time.deltaTime / 3.4f)
                    {
                        float k = 1f - (1f - t) * (1f - t);
                        target.position = a + move * k;
                        target.rotation = r * Quaternion.Euler(0f, 28f * k * k, 0f);
                        yield return null;
                    }
                    break;
                case ScareKind.DoorSlam:
                    Door best = null;
                    float d = 7f;
                    foreach (var q in FindObjectsByType<Door>(FindObjectsInactive.Exclude))
                    {
                        float x = Vector3.Distance(q.transform.position, transform.position);
                        if (x < d) { d = x; best = q; }
                    }
                    if (best != null) { best.Swing(false, g.player.transform.position, false); Sfx.I.PlayAt("slam", best.transform.position + Vector3.up, 1f, 40f); }
                    break;
                case ScareKind.Phone:
                    for (int i = 0; i < 6; i++)
                    {
                        Sfx.I.PlayAt("phone_ring", target.position, 0.9f, 30f, 0f);
                        for (float t = 0f; t < 2.4f; t += Time.deltaTime)
                        {
                            if (Vector3.Distance(g.player.transform.position, target.position) < 2.1f)
                            {
                                Sfx.I.PlayAt("click", target.position, 1f, 10f);
                                Sfx.I.PlayAt("mask_breath", target.position, 1f, 8f, 0f);
                                g.ui.Subtitle(line, 5f);
                                yield break;
                            }
                            yield return null;
                        }
                    }
                    break;
                case ScareKind.Runner:
                    if (runner == null) break;
                    var go = Instantiate(runner, target.position, Quaternion.LookRotation(move));
                    foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
                    var an = go.GetComponentInChildren<Animator>();
                    float speed = 5.2f, len = move.magnitude;
                    an.SetFloat("Speed", speed);
                    an.speed = 1.2f;
                    Sfx.I.Play("sting", 0.45f);
                    float step = 0f;
                    for (float s = 0f; s < len; s += speed * Time.deltaTime)
                    {
                        go.transform.position = target.position + move / len * s;
                        step += speed * Time.deltaTime;
                        if (step > 1.1f) { step = 0f; Sfx.I.PlayAt("step_stone" + Random.Range(0, 3), go.transform.position, 0.9f, 25f); }
                        yield return null;
                    }
                    Destroy(go);
                    break;
            }
            if (kind != ScareKind.Phone && !string.IsNullOrEmpty(line)) g.ui.Subtitle(line, 3.5f);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
