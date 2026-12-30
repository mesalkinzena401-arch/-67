using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace P67
{
    /// <summary>ИИ врага: патруль, проверка шума, погоня, поиск, атака.</summary>
    public class Enemy : MonoBehaviour
    {
        public enum State { Idle, Patrol, Investigate, Chase, Attack, Search, Stunned }

        struct Stats
        {
            public float walk, run, walkClip, runClip, sight, hearing, damage, attackTime, hitMoment, reach;
        }

        public static readonly List<Enemy> All = new List<Enemy>();
        const int SolidMask = (1 << 0) | (1 << 8);

        public EnemyKind Kind { get; private set; }
        public State Current { get; private set; }
        public bool Passive { get; private set; }
        public bool Hunting { get; private set; }
        public bool IsMoving => agent != null && agent.enabled && agent.velocity.sqrMagnitude > 0.02f;

        Stats s;
        NavMeshAgent agent;
        Animator anim;
        Transform head;
        Transform[] patrol;
        string[] lines;
        float timer, stuckTimer, repath, stepDist, voiceTimer, alert, stunCooldown, lineTimer, sinceSeen = 99f, chaseTime;
        int patrolIndex, searchLeft;
        bool hitDone;
        Vector3 target, lastPos;
        static readonly int SpeedId = Animator.StringToHash("Speed");
        static readonly int AttackId = Animator.StringToHash("Attack");

        static Stats For(EnemyKind k)
        {
            switch (k)
            {
                case EnemyKind.Whisperer: return new Stats { walk = 0.9f, run = 4.8f, walkClip = 0.51f, runClip = 4.06f, sight = 13f, hearing = 1f, damage = 28f, attackTime = 1.4f, hitMoment = 0.62f, reach = 1.5f };
                case EnemyKind.Bandaged: return new Stats { walk = 1.0f, run = 4.25f, walkClip = 0.67f, runClip = 3.1f, sight = 12f, hearing = 0.9f, damage = 42f, attackTime = 1.75f, hitMoment = 0.85f, reach = 1.65f };
                case EnemyKind.Blind: return new Stats { walk = 0.6f, run = 3.7f, walkClip = 0.36f, runClip = 2.25f, sight = 0f, hearing = 1.7f, damage = 34f, attackTime = 1.6f, hitMoment = 0.80f, reach = 1.6f };
                case EnemyKind.Nurse: return new Stats { walk = 1.25f, run = 4.65f, walkClip = 0.97f, runClip = 3.07f, sight = 15f, hearing = 1.15f, damage = 0f, attackTime = 1.55f, hitMoment = 0.68f, reach = 1.6f };
                case EnemyKind.Crawler: return new Stats { walk = 0.75f, run = 5.5f, walkClip = 0.55f, runClip = 2.9f, sight = 9f, hearing = 1.35f, damage = 24f, attackTime = 1.2f, hitMoment = 0.50f, reach = 1.55f };
                case EnemyKind.Tall: return new Stats { walk = 0.85f, run = 4.5f, walkClip = 0.54f, runClip = 4.6f, sight = 16f, hearing = 0.9f, damage = 48f, attackTime = 1.8f, hitMoment = 0.80f, reach = 2.15f };
                case EnemyKind.Woman: return new Stats { walk = 0.7f, run = 3.9f, walkClip = 0.47f, runClip = 4.1f, sight = 12f, hearing = 1f, damage = 26f, attackTime = 1.35f, hitMoment = 0.60f, reach = 1.5f };
                case EnemyKind.Doctor: return new Stats { walk = 1.1f, run = 4.6f, walkClip = 0.86f, runClip = 3.15f, sight = 14f, hearing = 1.1f, damage = 55f, attackTime = 1.55f, hitMoment = 0.68f, reach = 1.65f };
                default: return new Stats { walk = 1.05f, run = 4.45f, walkClip = 0.71f, runClip = 2.9f, sight = 15f, hearing = 1f, damage = 65f, attackTime = 1.9f, hitMoment = 0.90f, reach = 1.95f };
            }
        }

        public void Init(EnemySpawn spawn)
        {
            Kind = spawn.kind;
            Passive = spawn.passive;
            Hunting = spawn.hunting;
            patrol = spawn.patrol;
            lines = spawn.lines;
            s = For(Kind);

            foreach (var c in GetComponentsInChildren<Collider>())
            {
                c.gameObject.layer = 2;
                if (Kind == EnemyKind.Crawler && c is CapsuleCollider cap) { cap.height *= 0.4f; cap.center = new Vector3(0f, cap.center.y * 0.4f, 0f); }
            }
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.32f;
            agent.height = 1.8f;
            agent.angularSpeed = 420f;
            agent.acceleration = 14f;
            agent.stoppingDistance = 0.3f;
            agent.autoTraverseOffMeshLink = false;
            if (NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas)) agent.Warp(hit.position);
            anim = GetComponentInChildren<Animator>();
            foreach (var t in GetComponentsInChildren<Transform>()) if (t.name == "Head") head = t;
            if (head == null) head = transform;
            lastPos = transform.position;
            voiceTimer = Random.Range(2f, 7f);
            timer = Random.Range(0.5f, 3f);
            Current = State.Idle;
        }

        void OnEnable() { All.Add(this); Noise.Made += Hear; }
        void OnDisable() { All.Remove(this); Noise.Made -= Hear; }

        Player P => Game.I != null ? Game.I.player : null;

        void Hear(Vector3 pos, float radius)
        {
            if (Passive || agent == null || Current == State.Attack || Current == State.Stunned || Current == State.Chase) return;
            var d = pos - transform.position;
            d.y *= 2.2f;
            if (d.magnitude > radius * s.hearing) return;
            alert = Mathf.Max(alert, 0.35f);
            if (Kind == EnemyKind.Blind && d.magnitude < 7f && radius > 4f) { BeginChase(); target = pos; return; }
            GoInvestigate(pos);
        }

        void GoInvestigate(Vector3 pos)
        {
            if (NavMesh.SamplePosition(pos, out var hit, 4f, NavMesh.AllAreas)) pos = hit.position;
            target = pos;
            if (Current != State.Investigate) Growl(0.6f);
            Set(State.Investigate);
            agent.speed = Mathf.Lerp(s.walk, s.run, 0.45f);
            agent.SetDestination(target);
        }

        void Growl(float volume)
        {
            if (Kind == EnemyKind.Nurse) Sfx.I.PlayAt("nurse_hum", head.position, volume, 26f);
            else if (Kind == EnemyKind.Warden || Kind == EnemyKind.Tall) Sfx.I.PlayAt("growl", head.position, volume * (Kind == EnemyKind.Tall ? 0.6f : 1f), 34f, 0.15f);
            else if (Kind == EnemyKind.Woman) Sfx.I.PlayAt(Random.value < 0.7f ? "cry" : "laugh", head.position, volume * 1.2f, 32f);
            else if (Kind == EnemyKind.Crawler) Sfx.I.PlayAt("crawl_voice", head.position, volume, 22f, 0.12f);
            else if (Kind == EnemyKind.Doctor) Sfx.I.PlayAt("mask_breath", head.position, volume * 1.2f, 22f);
            else Sfx.I.PlayAt("mumble" + Random.Range(0, 3), head.position, volume, 20f);
        }

        void BeginChase()
        {
            if (Current == State.Chase) return;
            Set(State.Chase);
            sinceSeen = 0f;
            chaseTime = 0f;
            if (Kind == EnemyKind.Woman)
            {
                // Её крик созывает остальных
                Sfx.I.PlayAt("woman_scream", head.position, 1f, 60f);
                foreach (var e in All)
                    if (e != null && e != this && !e.Passive && e.Current != State.Chase && e.Current != State.Attack && Vector3.Distance(e.transform.position, transform.position) < 38f) e.Hear(P.transform.position, 60f);
            }
            else if (Kind == EnemyKind.Crawler) Sfx.I.PlayAt("crawl_voice", head.position, 1f, 40f);
            else if (Kind == EnemyKind.Warden) Sfx.I.PlayAt("growl", head.position, 1f, 45f);
            else if (Kind != EnemyKind.Nurse) Sfx.I.PlayAt("scream" + Random.Range(0, 3), head.position, 0.9f, 40f);
            if (!Hunting) Sfx.I.Play("sting", 0.55f);
        }

        void Set(State st)
        {
            Current = st;
            timer = 0f;
            hitDone = false;
            if (agent.isOnNavMesh) agent.isStopped = st == State.Idle || st == State.Attack || st == State.Stunned;
        }

        public void Hunt() { Hunting = true; }

        public void Calm()
        {
            if (agent == null) return;
            alert = 0f;
            Set(State.Idle);
        }

        bool Sees(Player p)
        {
            if (s.sight <= 0f || p.Hidden) return false;
            float range = s.sight * (p.Crouching ? 0.62f : 1f) * (p.FlashlightOn ? 1.35f : 1f);
            var eye = head.position + transform.forward * 0.15f;
            var to = p.cam.transform.position - eye;
            float dist = to.magnitude;
            if (dist > range) return false;
            if (dist > 2f && Vector3.Angle(transform.forward, Vector3.ProjectOnPlane(to, Vector3.up)) > 62f) return false;
            return !Physics.Raycast(eye, to / dist, dist - 0.25f, SolidMask, QueryTriggerInteraction.Ignore);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.State != RunState.Playing || agent == null) return;
            var p = P;
            float dt = Time.deltaTime;
            float dist = Vector3.Distance(transform.position, p.transform.position);
            timer += dt;
            stunCooldown -= dt;

            if (dist > 95f && !Hunting) { agent.velocity = Vector3.zero; if (agent.isOnNavMesh) agent.isStopped = true; return; }
            if (!agent.isOnNavMesh)
            {
                if (NavMesh.SamplePosition(transform.position, out var hit, 6f, NavMesh.AllAreas)) agent.Warp(hit.position);
                return;
            }

            Animate(dt);
            Voice(dt, dist);
            if (Passive) { UpdatePassive(p, dist, dt); return; }
            if (Mathf.Abs(transform.position.y - p.transform.position.y) > 2.6f && Current == State.Attack) Set(State.Chase);

            bool sees = Sees(p);
            bool touch = dist < 1.25f && !p.Hidden;
            sinceSeen = sees || touch ? 0f : sinceSeen + dt;
            if (sees) alert += dt * Mathf.Lerp(3.5f, 0.9f, dist / s.sight);
            else alert = Mathf.Max(0f, alert - dt * 0.25f);

            if (Kind == EnemyKind.Warden) CheckBlinded(p, dist);

            switch (Current)
            {
                case State.Idle:
                    if (Hunting) { BeginChase(); break; }
                    if (Noticed(sees, touch)) break;
                    if (timer > 2.5f) NextPatrol();
                    break;
                case State.Patrol:
                    if (Hunting) { BeginChase(); break; }
                    if (Noticed(sees, touch)) break;
                    if (Arrived() || Stuck(dt)) { Set(State.Idle); timer = Random.Range(-2f, 1.5f); }
                    break;
                case State.Investigate:
                    if (Noticed(sees, touch)) break;
                    if (Arrived() || Stuck(dt)) BeginSearch(target);
                    break;
                case State.Search:
                    if (Noticed(sees, touch)) break;
                    UpdateSearch(p, dt);
                    break;
                case State.Chase:
                    UpdateChase(p, dist, dt);
                    break;
                case State.Attack:
                    UpdateAttack(p, dist);
                    break;
                case State.Stunned:
                    if (timer > 2f) { stunCooldown = 7f; Set(State.Chase); sinceSeen = 0f; }
                    break;
            }
        }

        bool Noticed(bool sees, bool touch)
        {
            if (touch || alert >= 1f) { alert = 1f; BeginChase(); return true; }
            if (sees && alert > 0.4f && Current != State.Investigate) { GoInvestigate(P.transform.position); return true; }
            return false;
        }

        bool Arrived() => !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.35f;

        bool Stuck(float dt)
        {
            stuckTimer = agent.velocity.magnitude < 0.08f && !agent.pathPending ? stuckTimer + dt : 0f;
            if (stuckTimer < 2.5f) return false;
            stuckTimer = 0f;
            return true;
        }

        void NextPatrol()
        {
            Set(State.Patrol);
            agent.speed = s.walk;
            Vector3 pos;
            if (patrol != null && patrol.Length > 0)
            {
                patrolIndex = (patrolIndex + Random.Range(1, Mathf.Max(2, patrol.Length))) % patrol.Length;
                pos = patrol[patrolIndex].position;
            }
            else
            {
                var r = Random.insideUnitSphere * 14f;
                pos = transform.position + new Vector3(r.x, 0f, r.z);
            }
            if (NavMesh.SamplePosition(pos, out var hit, 5f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        void BeginSearch(Vector3 around)
        {
            Set(State.Search);
            target = around;
            searchLeft = Kind == EnemyKind.Nurse || Kind == EnemyKind.Warden ? 5 : 3;
            agent.speed = Mathf.Lerp(s.walk, s.run, 0.3f);
        }

        void UpdateSearch(Player p, float dt)
        {
            // Медсестра и Смотритель иногда заглядывают в шкафы
            if (p.Hidden && (Kind == EnemyKind.Nurse || Kind == EnemyKind.Warden) && Vector3.Distance(transform.position, p.transform.position) < 1.7f && timer > 1.2f)
            {
                timer = 0f;
                if (Random.value < 0.22f) { p.PulledOut(); alert = 1f; BeginChase(); return; }
            }
            if (!Arrived() && !Stuck(dt)) return;
            if (timer < 1.4f) return;
            timer = 0f;
            if (searchLeft-- <= 0) { alert = 0f; Set(State.Idle); return; }
            var r = Random.insideUnitCircle * 7f;
            var pos = target + new Vector3(r.x, 0f, r.y);
            if (NavMesh.SamplePosition(pos, out var hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        void UpdateChase(Player p, float dist, float dt)
        {
            agent.speed = s.run;
            chaseTime += dt;
            // Ползун бросается рывками: от рывка не убежать, но между ними он почти беспомощен
            if (Kind == EnemyKind.Crawler) agent.speed = chaseTime % 6f < 2.6f ? s.run : 2.4f;
            if (Hunting)
            {
                agent.speed = dist > 55f ? 7.5f : dist > 28f ? 5.3f : 4.55f;
                if (!p.Hidden) sinceSeen = Mathf.Min(sinceSeen, 1f);
            }
            if (p.Hidden)
            {
                // Если враг видел, как игрок прячется, он его достанет
                if (sinceSeen < 1.3f && dist < 9f)
                {
                    agent.SetDestination(p.HideExit);
                    if (dist < 1.9f) { p.PulledOut(); sinceSeen = 0f; }
                    return;
                }
                if (sinceSeen > 2.5f) { BeginSearch(p.transform.position + Random.insideUnitSphere * 5f); return; }
            }
            else if (sinceSeen < 1.6f || (Kind == EnemyKind.Blind && !p.Crouching && dist < 9f)) target = p.transform.position;

            repath -= dt;
            if (repath <= 0f)
            {
                repath = 0.18f;
                if (NavMesh.SamplePosition(target, out var hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            }

            if (!p.Hidden && dist < s.reach && Mathf.Abs(transform.position.y - p.transform.position.y) < 1.5f)
            {
                Set(State.Attack);
                agent.velocity = Vector3.zero;
                anim.speed = 1f;
                anim.SetTrigger(AttackId);
                if (Kind == EnemyKind.Warden) Sfx.I.PlayAt("growl", head.position, 0.8f, 25f);
                return;
            }
            float lose = Kind == EnemyKind.Blind ? 3.5f : 6f;
            if (!Hunting && sinceSeen > lose) { Growl(0.7f); BeginSearch(target); }
        }

        void UpdateAttack(Player p, float dist)
        {
            var to = Vector3.ProjectOnPlane(p.transform.position - transform.position, Vector3.up);
            if (to.sqrMagnitude > 0.01f && timer < s.hitMoment)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 360f * Time.deltaTime);
            if (!hitDone && timer >= s.hitMoment)
            {
                hitDone = true;
                if (dist < s.reach + 0.45f && !p.Hidden)
                {
                    if (Kind == EnemyKind.Nurse)
                    {
                        Sfx.I.Play("inject", 1f);
                        Game.I.CaughtByNurse();
                        return;
                    }
                    Sfx.I.PlayAt("hit", p.cam.transform.position, 1f, 15f);
                    p.Damage(s.damage, transform.position);
                }
            }
            if (timer > s.attackTime) { Set(State.Chase); sinceSeen = 0f; }
        }

        void CheckBlinded(Player p, float dist)
        {
            if (Current != State.Chase || stunCooldown > 0f || !p.FlashlightOn || dist > 11f || p.Hidden) return;
            var to = head.position - p.cam.transform.position;
            if (Vector3.Angle(p.cam.transform.forward, to) > 7f || Vector3.Angle(transform.forward, -to) > 70f) return;
            if (Physics.Raycast(p.cam.transform.position, to.normalized, to.magnitude - 0.3f, SolidMask, QueryTriggerInteraction.Ignore)) return;
            Set(State.Stunned);
            agent.velocity = Vector3.zero;
            Sfx.I.PlayAt("growl", head.position, 1f, 35f);
            Game.I.ui.Subtitle("Свет ослепил его! Бежать!", 2f);
        }

        void UpdatePassive(Player p, float dist, float dt)
        {
            lineTimer -= dt;
            if (dist < 5.5f && !p.Hidden)
            {
                var to = Vector3.ProjectOnPlane(p.transform.position - transform.position, Vector3.up);
                if (to.sqrMagnitude > 0.05f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 70f * dt);
                if (lineTimer <= 0f && dist < 4.2f && lines != null && lines.Length > 0)
                {
                    lineTimer = 9f;
                    Game.I.ui.Subtitle("Пациент: «" + lines[patrolIndex % lines.Length] + "»", 4f);
                    patrolIndex++;
                    Sfx.I.PlayAt("mumble" + Random.Range(0, 3), head.position, 0.8f, 14f);
                }
            }
        }

        void Animate(float dt)
        {
            float v = agent.velocity.magnitude;
            if (Current == State.Attack) return;
            anim.SetFloat(SpeedId, v);
            anim.speed = Current == State.Stunned ? 0.35f : v < 0.12f ? 1f : v < 1.6f ? Mathf.Clamp(v / s.walkClip, 0.7f, 1.9f) : Mathf.Clamp(v / s.runClip, 0.75f, 1.8f);

            stepDist += Vector3.Distance(transform.position, lastPos);
            lastPos = transform.position;
            float stride = v > 1.6f ? 1.15f : 0.62f;
            if (stepDist < stride) return;
            stepDist = 0f;
            if (Kind == EnemyKind.Crawler) Sfx.I.PlayAt("drag" + Random.Range(0, 3), transform.position, 0.8f, 20f);
            else if (Kind == EnemyKind.Nurse) Sfx.I.PlayAt("heels" + Random.Range(0, 2), transform.position, 0.75f, 30f);
            else Sfx.I.PlayAt((IndoorZone.At(transform.position + Vector3.up) != null ? "step_stone" : "step_grass") + Random.Range(0, 3), transform.position, Kind == EnemyKind.Warden ? 1f : 0.5f, Kind == EnemyKind.Warden ? 28f : 16f);
        }

        void Voice(float dt, float dist)
        {
            voiceTimer -= dt;
            if (voiceTimer > 0f || dist > 30f) return;
            voiceTimer = Random.Range(6f, 15f);
            if (Current != State.Chase && Current != State.Attack) Growl(0.55f);
        }
    }
}
