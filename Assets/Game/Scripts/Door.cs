using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace P67
{
    public class Door : Interactable
    {
        public Transform leaf;
        [Tooltip("Какой предмет открывает дверь. Пусто: дверь не заперта")] public string key;
        [Tooltip("Дверь работает только после запуска генератора")] public bool needsPower;
        public string lockedLine = "Заперто.";
        public string unlockLine;
        public bool metal;

        bool open, moving;
        NavMeshObstacle obstacle;
        float autoTimer;

        public bool Open => open;
        public bool Unlocked =>
            (string.IsNullOrEmpty(key) || Game.I.HasFlag("open_" + uid)) && (!needsPower || Game.I.HasFlag("generator"));

        public override string Prompt => Unlocked ? (open ? "Закрыть дверь" : "Открыть дверь") : "Дверь заперта";

        void Awake()
        {
            obstacle = GetComponentInChildren<NavMeshObstacle>(true);
            if (obstacle != null) obstacle.enabled = !string.IsNullOrEmpty(key) || needsPower;
        }

        public override void Use(Player player)
        {
            if (moving) return;
            var g = Game.I;
            if (!Unlocked)
            {
                if (needsPower && !g.HasFlag("generator"))
                {
                    Locked("Электрический замок. Нужно запустить генератор в секторе B.");
                    return;
                }
                if (!g.Has(key)) { Locked(lockedLine); return; }
                g.SetFlag("open_" + uid);
                g.ui.Toast("Дверь открыта ключом");
                if (!string.IsNullOrEmpty(unlockLine)) g.ui.Subtitle(unlockLine, 3.5f);
            }
            bool quiet = player.Crouching;
            Swing(!open, player.transform.position, quiet);
            Noise.Emit(transform.position, quiet ? 2.5f : 8f);
        }

        void Locked(string line)
        {
            Sfx.I.PlayAt("door_locked", leaf.position + Vector3.up, 0.9f, 18f);
            Noise.Emit(transform.position, 6f);
            Game.I.ui.Subtitle(line, 3f);
        }

        public void Swing(bool toOpen, Vector3 from, bool quiet)
        {
            if (moving || toOpen == open) return;
            open = toOpen;
            if (obstacle != null) obstacle.enabled = false;
            Sfx.I.PlayAt(toOpen ? "door_creak" : "door_close", leaf.position + Vector3.up, quiet ? 0.18f : 0.6f, 22f, 0.12f);
            float side = Vector3.Dot(transform.forward, from - transform.position) > 0f ? 1f : -1f;
            StartCoroutine(Rotate(toOpen ? 100f * side : 0f, quiet ? 1.1f : 0.55f));
        }

        IEnumerator Rotate(float angle, float time)
        {
            moving = true;
            var a = leaf.localRotation;
            var b = Quaternion.Euler(0f, angle, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / time)
            {
                leaf.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            leaf.localRotation = b;
            moving = false;
        }

        void Update()
        {
            // Враги сами открывают незапертые двери
            autoTimer -= Time.deltaTime;
            if (autoTimer > 0f || open || moving || Game.I == null || !Unlocked) return;
            autoTimer = 0.15f;
            foreach (var e in Enemy.All)
            {
                if (e == null || !e.IsMoving) continue;
                var d = e.transform.position - transform.position;
                if (Mathf.Abs(d.y) < 1.5f && d.sqrMagnitude < 2.2f) { Swing(true, e.transform.position, false); return; }
            }
        }

        public override void Restore(SaveData data)
        {
            if (obstacle != null) obstacle.enabled = !Unlocked;
        }
    }
}
