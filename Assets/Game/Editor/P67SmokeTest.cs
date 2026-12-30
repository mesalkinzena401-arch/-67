using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Автопроверка: сама проходит игру от пристани до побега и пишет отчёт в Logs/P67Play.txt.</summary>
    [InitializeOnLoad]
    public static class P67SmokeTest
    {
        const string Key = "p67_smoke";
        static IEnumerator run;
        static StringBuilder log;
        static float wait;
        static double last, lastTick;
        static int lastFrame;
        static bool walk;
        static string OutFile => walk ? "Logs/P67Walk.txt" : "Logs/P67Play.txt";

        static P67SmokeTest()
        {
            EditorApplication.playModeStateChanged += s =>
            {
                if (s == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false)) Begin();
                if (s == PlayModeStateChange.ExitingPlayMode && run != null) Finish("остановлено вручную");
            };
        }

        [MenuItem("Пациент 67/Автопроверка прохождения", priority = 21)]
        public static void Launch() => Launch(false);

        [MenuItem("Пациент 67/Пройти игру пешком", priority = 21)]
        public static void LaunchWalk() => Launch(true);

        static void Launch(bool walking)
        {
            SessionState.SetBool(Key + "_walk", walking);
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(P67Builder.ScenePath);
            string save = Path.Combine(Application.persistentDataPath, "patient67_save.json");
            if (File.Exists(save)) File.Copy(save, save + ".bak", true);
            SessionState.SetBool(Key, true);
            EditorApplication.isPlaying = true;
        }

        static void Begin()
        {
            SessionState.SetBool(Key, false);
            log = new StringBuilder("Автопроверка " + System.DateTime.Now + "\n");
            Directory.CreateDirectory("Logs/P67Shots");
            Application.logMessageReceived += OnLog;
            walk = SessionState.GetBool(Key + "_walk", false);
            run = walk ? Walking() : Steps();
            last = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        static void OnLog(string m, string st, LogType t)
        {
            if (t == LogType.Error || t == LogType.Exception || t == LogType.Assert) log.AppendLine("  ОШИБКА В КОНСОЛИ: " + m + "\n" + st);
            else if (t == LogType.Warning) log.AppendLine("  предупреждение: " + m);
        }

        static void Finish(string how)
        {
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            run = null;
            log.AppendLine("ИТОГ: " + how);
            File.WriteAllText(OutFile, log.ToString());
            string save = Path.Combine(Application.persistentDataPath, "patient67_save.json");
            if (File.Exists(save + ".bak")) { File.Copy(save + ".bak", save, true); File.Delete(save + ".bak"); }
            else if (File.Exists(save)) File.Delete(save);
            Debug.Log("Автопроверка: " + how);
        }

        static void Tick()
        {
            // В фоне редактор почти не обновляет игру, поэтому просим кадр сами и считаем время по игре
            if (EditorApplication.isPaused) EditorApplication.isPaused = false;
            if (EditorApplication.timeSinceStartup - lastTick < 0.014) return;   // не чаще 60 раз в секунду, чтобы не перегружать компьютер
            lastTick = EditorApplication.timeSinceStartup;
            EditorApplication.QueuePlayerLoopUpdate();
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            wait -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (walk) { frames++; frameTime += Time.unscaledDeltaTime; if (Game.I != null && Game.I.State == RunState.Playing) Time.timeScale = 2f; }
            if (EditorApplication.timeSinceStartup - last > (walk ? 1500.0 : 480.0)) { Finish("слишком долго"); EditorApplication.isPlaying = false; return; }
            if (wait > 0f || run == null) return;
            try
            {
                File.WriteAllText(OutFile, log.ToString());
                if (!run.MoveNext()) { Finish("пройдено"); EditorApplication.isPlaying = false; return; }
                wait = run.Current is float f ? f : 0.05f;
            }
            catch (System.Exception e) { log.AppendLine("СБОЙ: " + e); Finish("сбой"); EditorApplication.isPlaying = false; }
        }

        static void Expect(bool ok, string what) => log.AppendLine((ok ? "  ок: " : "  НЕ ТАК: ") + what);
        static void Shot(string n) => ScreenCapture.CaptureScreenshot("Logs/P67Shots/play_" + n + ".png");

        static IEnumerable Use(string uid)
        {
            var i = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include).FirstOrDefault(q => q.uid == uid);
            if (i == null) { log.AppendLine("  НЕ ТАК: нет объекта " + uid); yield break; }
            foreach (var e in Enemy.All.ToArray()) if (e != null && Vector3.Distance(e.transform.position, i.transform.position) < 14f && !e.Passive) Object.Destroy(e.gameObject);
            var p = Game.I.player;
            if (!(i is Door)) { p.Teleport(i.transform.position + Vector3.up * 0.2f, 0f); }
            i.Use(p);
            yield return 0.15f;
            if (Game.I.State == RunState.Reading) Game.I.CloseRead();
            yield return 0.1f;
        }

        static IEnumerator Steps()
        {
            yield return 2.5f;
            Expect(Game.I.State == RunState.Title, "главное меню");
            Shot("01_title"); yield return 0.6f;
            Game.I.NewGame(); yield return 2f;
            Expect(Game.I.State == RunState.Cutscene, "кат-сцена началась");
            yield return 3f; Shot("02a_cut"); yield return 4.5f; Shot("02b_cut"); yield return 5.5f; Shot("02c_cut"); yield return 6f; Shot("02d_cut"); yield return 6f; Shot("02e_cut"); yield return 13f; Shot("02f_cut"); yield return 7f; Shot("02f2_cut"); yield return 7f; Shot("02g_cut"); yield return 5f; Shot("02h_cut"); yield return 6f; Shot("02i_cut"); yield return 1f;
            for (int i = 0; i < 60 && Game.I.State == RunState.Cutscene; i++) yield return 0.5f;
            Expect(Game.I.State == RunState.Playing, "после кат-сцены началась игра"); yield return 2f;
            Shot("03_pier"); yield return 0.6f;
            foreach (var w in Use("journal")) yield return w;
            Expect(Game.I.Data.stage == 1, "этап 1, сектор A");
            var a = GameObject.Find("Sector_A").transform;
            Game.I.player.Teleport(new Vector3(0f, 11.4f, -11f), 0f); yield return 2f;
            Shot("04_hall"); yield return 0.6f;
            foreach (var u in new[] { "a_flash", "a_map", "a_list", "a_doc" }) foreach (var w in Use(u)) yield return w;
            Game.I.player.Teleport(new Vector3(-12f, 11.4f, 0f), 90f); yield return 1f;
            Shot("04b_light"); yield return 0.5f;
            Game.I.ui.ToggleMap(); yield return 0.3f; Shot("05_map"); yield return 0.6f; Game.I.ui.ToggleMap();
            foreach (var u in new[] { "a_okey", "a_keyb" }) foreach (var w in Use(u)) yield return w;
            Expect(Game.I.Data.stage == 2, "этап 2, сектор B");
            float h = Game.I.player.Health; Game.I.player.Damage(30f, Vector3.zero); Expect(Mathf.Abs(Game.I.player.Health - (h - 30f)) < 0.1f, "урон");
            yield return 0.3f; Game.I.player.Damage(500f, Vector3.zero); Expect(Game.I.State == RunState.Dead, "смерть"); yield return 0.5f; Shot("06_dead"); yield return 0.6f;
            Game.I.Continue(); yield return 2.5f;
            Expect(Game.I.State == RunState.Playing && Game.I.Data.stage == 2 && Game.I.Has("keyB"), "загрузка после смерти");
            Expect(Enemy.All.Count > 4, "враги на месте: " + Enemy.All.Count);
            // враг находит игрока
            var foe = Enemy.All.FirstOrDefault(e => e.Kind == EnemyKind.Nurse);
            Expect(foe != null, "Медсестра в секторе B");
            if (foe != null)
            {
                Game.I.player.Teleport(foe.transform.position + foe.transform.forward * 5f + Vector3.up * 0.1f, foe.transform.eulerAngles.y + 180f);
                for (int i = 0; i < 60 && Game.I.State == RunState.Playing; i++) { if (i == 5) Shot("07_nurse"); yield return 0.25f; }
                Expect(Game.I.State == RunState.Ended, "Медсестра догнала и поймала");
                if (Game.I.State == RunState.Playing) Game.I.CaughtByNurse();
                yield return 9.5f; Shot("08_ending_nurse"); yield return 4f; Shot("08b_ending_nurse"); yield return 8f; Shot("09_ending_text"); yield return 0.6f;
                Game.I.Continue(); yield return 2.5f;
            }
            foreach (var w in Use("b_main")) yield return w;
            Expect(Game.I.HasFlag("open_b_main"), "дверь сектора B открыта ключом");
            foreach (var u in new[] { "b_fuse", "b_generator", "b_can", "b_doc", "b_keyc" }) foreach (var w in Use(u)) yield return w;
            Expect(Game.I.Data.stage == 3, "этап 3, сектор C");
            Game.I.player.Teleport(new Vector3(-135f, 10.4f, 17.6f), 270f); yield return 1.5f; Shot("10_b_light"); yield return 0.6f;
            foreach (var u in new[] { "c_main", "c_doc", "g_doc", "h_doc" }) foreach (var w in Use(u)) yield return w;
            Expect(Game.I.HasFlag("open_c_main"), "форт открыт");
            Expect(Game.I.DocumentCount == 5, "документы: " + Game.I.DocumentCount);
            foreach (var u in new[] { "c_letters", "c_shed", "c_card" }) foreach (var w in Use(u)) yield return w;
            Expect(Game.I.Data.stage == 4, "этап 4, побег");
            yield return 1f; Shot("11_escape"); yield return 0.6f;
            var ward = Enemy.All.FirstOrDefault(e => e.Kind == EnemyKind.Warden);
            Expect(ward != null, "Смотритель вышел на охоту");
            if (ward != null) { var from = ward.transform.position; yield return 5f; Expect(ward != null && Vector3.Distance(from, ward.transform.position) > 1.5f, "Смотритель идёт за игроком"); Shot("12_warden"); yield return 0.6f; }
            if (Game.I.State != RunState.Playing) { Game.I.Continue(); yield return 2.5f; }
            Expect(Game.I.Data.stage == 4, "загрузка на этапе побега");
            foreach (var w in Use("journal")) yield return w;
            foreach (var w in Use("shed")) yield return w;
            Game.I.player.Teleport(new Vector3(34f, 1.5f, -224.5f), 180f); yield return 1f; Shot("13_boat"); yield return 0.6f;
            var boat = Object.FindAnyObjectByType<BoatItem>();
            boat.Use(Game.I.player); yield return 2.5f;
            foreach (var e in Enemy.All.ToArray()) if (e != null) Object.Destroy(e.gameObject);
            boat.SkipWarmup(); yield return 0.5f;
            boat.Use(Game.I.player); Expect(Game.I.State == RunState.Ended, "лодка отплыла");
            yield return 9f; Shot("14_boat_ending"); yield return 13f; Shot("15_truth"); yield return 0.8f;
        }

        // ---------- прохождение пешком ----------
        static int frames;
        static float frameTime;
        static float walked;

        static Vector3 Ground(Vector3 p) => UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 3f, -1) ? h.position : p;

        /// <summary>Ведёт настоящего игрока по коридорам и лестницам, открывает двери, прыгает, если застрял.</summary>
        static IEnumerable GoTo(string name, Vector3 goal, float near)
        {
            var p = Game.I.player;
            var path = new UnityEngine.AI.NavMeshPath();
            float started = Time.time, stuck = 0f, repath = 0f, jump = 0f, way = 0f;
            var lastPos = p.transform.position;
            int corner = 1;
            goal = Ground(goal);
            while (true)
            {
                if (Game.I.State == RunState.Reading) Game.I.CloseRead();
                foreach (var e in Enemy.All.ToArray()) if (e != null && !e.Passive) Object.Destroy(e.gameObject);
                var pos = p.transform.position;
                way += Vector3.Distance(pos, lastPos); 
                float moved = Vector3.Distance(pos, lastPos); lastPos = pos;
                var flat = goal - pos; float dy = Mathf.Abs(flat.y); flat.y = 0f;
                if (flat.magnitude < near && dy < 1.6f) { p.bot.dir = Vector3.zero; walked += way; log.AppendLine("  дошёл: " + name + ", " + way.ToString("0") + " м за " + (Time.time - started).ToString("0") + " с"); yield return 0.02f; yield break; }
                if (Time.time - started > 260f) { p.bot.dir = Vector3.zero; log.AppendLine("  НЕ ТАК: не дошёл до " + name + ", стоит в " + pos + ", цель " + goal + ", путь " + path.status); Shot("stuck_" + name); yield return 0.6f; yield break; }
                repath -= Time.deltaTime;
                if (repath <= 0f) { repath = 0.5f; UnityEngine.AI.NavMesh.CalculatePath(Ground(pos), goal, -1, path); corner = 1; }
                var target = goal;
                while (corner < path.corners.Length) { var q = path.corners[corner] - pos; q.y = 0f; if (q.magnitude > 0.22f || corner == path.corners.Length - 1) { target = path.corners[corner]; break; } corner++; }
                var dir = target - pos; dir.y = 0f;
                p.bot.on = true; p.bot.run = true; p.bot.dir = dir.sqrMagnitude > 0.0004f ? dir.normalized : Vector3.zero;
                stuck = moved < 0.012f ? stuck + Time.deltaTime : 0f;
                jump -= Time.deltaTime;
                p.bot.jump = stuck > 0.5f && jump <= 0f; if (p.bot.jump) jump = 1.5f;
                foreach (var d in doors)
                {
                    if (d == null || d.Open || !d.Unlocked) continue;
                    var to = d.transform.position - pos; if (Mathf.Abs(to.y) > 1.5f) continue; to.y = 0f;
                    if (to.magnitude < 1.7f && (to.magnitude < 0.7f || Vector3.Dot(to.normalized, p.bot.dir) > 0.55f)) d.Use(p);
                }
                if (p.transform.position.y < -0.9f) { log.AppendLine("  НЕ ТАК: упал в воду по пути к " + name + " в " + pos); p.Teleport(goal, 0f); }
                yield return 0f;
            }
        }

        static Door[] doors;

        static IEnumerable Walk(string uid, float near = 1.7f)
        {
            var i = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include).FirstOrDefault(q => q.uid == uid);
            if (i == null) { log.AppendLine("  НЕ ТАК: нет объекта " + uid); yield break; }
            foreach (var w in GoTo(uid, i.transform.position, near)) yield return w;
            var p = Game.I.player; p.bot.dir = Vector3.zero;
            // проверяем, что предмет достаётся рукой и его не закрывает мебель
            var from = p.cam.transform.position; var box = i.GetComponentInChildren<Collider>().bounds.center; var line = box - from;
            if (!(i is Door) && Physics.Raycast(from, line.normalized, out var hit, line.magnitude + 0.3f, (1 << 0) | (1 << 8)) && hit.collider.GetComponentInParent<Interactable>() != i)
                log.AppendLine("  заслонён: " + uid + " мешает " + hit.collider.name + " (" + line.magnitude.ToString("0.0") + " м)");
            if (line.magnitude > 2.5f) log.AppendLine("  далеко: " + uid + " " + line.magnitude.ToString("0.0") + " м");
            i.Use(p); yield return 0.3f;
            if (Game.I.State == RunState.Reading) Game.I.CloseRead();
            yield return 0.1f;
        }

        static IEnumerator Walking()
        {
            frames = 0; frameTime = 0f; walked = 0f;
            yield return 2.5f;
            Game.I.NewGame(); yield return 4f;
            Game.I.intro.Skip(); yield return 3f;
            Expect(Game.I.State == RunState.Playing, "кат-сцену можно пропустить");
            var p = Game.I.player;
            doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include);
            // прыжок и бег
            p.bot.on = true; float y0 = p.transform.position.y, top = y0;
            p.bot.jump = true; yield return 0f; yield return 0f; p.bot.jump = false;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime) { top = Mathf.Max(top, p.transform.position.y); yield return 0f; }
            Expect(top - y0 > 0.7f && top - y0 < 1.3f, "прыжок " + (top - y0).ToString("0.00") + " м");
            foreach (var u in new[] { "journal" }) foreach (var w in Walk(u)) yield return w;
            Expect(Game.I.Data.stage == 1, "сектор A открыт");
            foreach (var u in new[] { "a_flash", "a_list", "a_map" }) foreach (var w in Walk(u)) yield return w;
            Shot("walk_hands"); yield return 0.5f;
            foreach (var u in new[] { "a2_diary", "a_okey", "a_office", "a_doc", "a3_note", "a_keyb" }) foreach (var w in Walk(u)) yield return w;
            Expect(Game.I.Data.stage == 2, "сектор A пройден");
            Shot("walk_floor3"); yield return 0.5f;
            foreach (var u in new[] { "h_doc", "b_main", "b_can", "b_doc", "b_fuse", "b_keyc", "b_generator" }) foreach (var w in Walk(u, u == "b_generator" ? 2.2f : 1.7f)) yield return w;
            Expect(Game.I.Data.stage == 3, "сектор B пройден");
            foreach (var u in new[] { "g_doc", "c_main", "c2_note", "c_doc", "c_letters", "c_card", "c_shed" }) foreach (var w in Walk(u)) yield return w;
            Expect(Game.I.Data.stage == 4, "сектор C пройден");
            Expect(Game.I.DocumentCount == 5, "документы " + Game.I.DocumentCount);
            foreach (var u in new[] { "journal", "shed" }) foreach (var w in Walk(u)) yield return w;
            foreach (var w in GoTo("лодка", new Vector3(34f, 1.4f, -225.5f), 1f)) yield return w;
            var boat = Object.FindAnyObjectByType<BoatItem>();
            boat.Use(p); yield return 3f; boat.SkipWarmup(); yield return 0.5f;
            boat.Use(p); Expect(Game.I.State == RunState.Ended, "лодка отплыла");
            log.AppendLine("  всего пешком " + walked.ToString("0") + " м, кадров в секунду в редакторе " + (frames / Mathf.Max(0.1f, frameTime)).ToString("0"));

            // каждый вид врага: видит, догоняет и бьёт
            Game.I.Continue(); yield return 3f;
            Time.timeScale = 1f;
            foreach (EnemyKind k in System.Enum.GetValues(typeof(EnemyKind)))
            {
                if (Game.I.State != RunState.Playing) { Game.I.Continue(); yield return 3f; }
                p = Game.I.player;
                foreach (var e in Enemy.All.ToArray()) if (e != null) Object.Destroy(e.gameObject);
                yield return 0.1f;
                var src = Object.FindObjectsByType<EnemySpawn>(FindObjectsInactive.Include).FirstOrDefault(q => q.kind == k && !q.passive && !q.onBoat && !q.hunting);
                if (src == null) { log.AppendLine("  НЕ ТАК: нет врага " + k); continue; }
                src.enemy = null;
                var foe = src.Spawn(); yield return 0.3f;
                var ahead = foe.transform.position + foe.transform.forward * 4f;
                p.bot.on = true; p.bot.dir = Vector3.zero;
                p.Teleport(Ground(ahead) + Vector3.up * 0.1f, foe.transform.eulerAngles.y + 180f);
                p.Setup(100f, 100f);
                if (k == EnemyKind.Blind) Noise.Emit(p.transform.position, 14f);
                float hp = p.Health; bool chased = false; float time = 0f;
                for (; time < 14f && Game.I.State == RunState.Playing && p.Health >= hp; time += Time.deltaTime) { if (foe.Current == Enemy.State.Chase) chased = true; if (time > 0.6f && time < 0.6f + Time.deltaTime) Shot("foe_" + k); yield return 0f; }
                Expect(chased && (p.Health < hp || Game.I.State != RunState.Playing), k + ": погоня и удар за " + time.ToString("0.0") + " с, урон " + (hp - p.Health).ToString("0"));
                yield return 0.5f;
            }
        }
    }
}
