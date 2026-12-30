using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace P67
{
    public enum RunState { Title, Playing, Paused, Reading, Dead, Ended, Cutscene }

    /// <summary>Единственный хозяин состояния игры: этапы, предметы, сохранения, концовки.</summary>
    [DefaultExecutionOrder(-100)]
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }
        public const int DocumentsTotal = 5;

        enum Boot { Title, New, Continue }
        static Boot boot = Boot.Title;

        [Header("Ссылки сцены")]
        public Player player;
        [Tooltip("Точка появления для каждого этапа 0-4")] public Transform[] checkpoints;
        public Transform titleView;
        public Transform wardenEscapeStart;
        public GameObject endingRoom;
        public Transform endingCamera;
        public Transform endingLookAt;
        public Cutscene intro;

        [NonSerialized] public UIRoot ui;
        public RunState State { get; private set; } = RunState.Title;
        public SaveData Data { get; private set; } = new SaveData();
        public event Action<RunState> StateChanged;

        EnemySpawn[] spawns;
        Action afterRead;
        bool boatStarted;
        public int ReadClosedFrame { get; private set; } = -1;

        public int DocumentCount => Data.items.Count(i => i.StartsWith("doc_"));
        public bool Has(string id) => Data.items.Contains(id);
        public bool HasFlag(string f) => Data.flags.Contains(f);

        void Awake()
        {
            I = this;
            Noise.Clear();
            Enemy.All.Clear();
            Time.timeScale = 1f;
            gameObject.AddComponent<Sfx>();
            ui = gameObject.AddComponent<UIRoot>();
            gameObject.AddComponent<Ambience>();
            GameSettings.Apply();
            // Не больше 60 кадров: видеокарта не греется впустую
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            if (endingRoom != null) endingRoom.SetActive(false);
        }

        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            spawns = FindObjectsByType<EnemySpawn>(FindObjectsInactive.Include);
            var b = boot;
            boot = Boot.Title;
            var save = b == Boot.Continue ? SaveData.Read() : null;
            if (b == Boot.Title || (b == Boot.Continue && save == null)) ShowTitle();
            else Begin(save);
        }

        // ---------- состояние ----------
        void Set(RunState s)
        {
            State = s;
            bool free = s == RunState.Playing;
            Cursor.lockState = free || s == RunState.Cutscene ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !free && s != RunState.Cutscene;
            Time.timeScale = s == RunState.Paused || s == RunState.Reading ? 0f : 1f;
            StateChanged?.Invoke(s);
            ui.OnState(s);
        }

        void ShowTitle()
        {
            player.Frozen = true;
            if (titleView != null) player.Teleport(titleView);
            Set(RunState.Title);
            ui.Fade(1f, 0f, 1.5f);
        }

        public void NewGame() => Reload(Boot.New);
        public void Continue() => Reload(Boot.Continue);
        public void ToTitle() => Reload(Boot.Title);

        void Reload(Boot b)
        {
            boot = b;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().buildIndex : 0);
        }

        void Begin(SaveData save)
        {
            Data = save ?? new SaveData();
            player.Frozen = false;
            player.Setup(Mathf.Max(60f, Data.health), Mathf.Max(35f, Data.battery));
            player.Teleport(checkpoints[Mathf.Clamp(Data.stage, 0, checkpoints.Length - 1)]);
            foreach (var i in FindObjectsByType<Interactable>(FindObjectsInactive.Include)) i.Restore(Data);
            if (save == null && intro != null)
            {
                player.Frozen = true;
                Set(RunState.Cutscene);
                intro.Play(() => EnterIsland(true));
                return;
            }
            EnterIsland(save == null);
        }

        void EnterIsland(bool fresh)
        {
            player.Frozen = false;
            player.Teleport(checkpoints[Mathf.Clamp(Data.stage, 0, checkpoints.Length - 1)]);
            Set(RunState.Playing);
            RefreshSpawns();
            RefreshObjective();
            ui.Fade(1f, 0f, 2f);
            if (fresh)
            {
                Save();
                ui.Subtitle("Воронов: «Пристань. Здесь должен быть журнал посетителей.»", 5f);
            }
            else if (Data.stage == 4) StartEscape(false);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (State == RunState.Reading)
            {
                if (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) CloseRead();
                return;
            }
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (State == RunState.Playing) { if (ui.MapOpen) ui.ToggleMap(); else Set(RunState.Paused); }
                else if (State == RunState.Paused) Resume();
            }
            if (State != RunState.Playing) return;
            if (kb.mKey.wasPressedThisFrame)
            {
                if (Has("map")) { Sfx.I.Play("paper", 0.6f); ui.ToggleMap(); }
                else ui.Subtitle("У меня нет карты острова.", 2f);
            }
            UpdateTension();
        }

        void UpdateTension()
        {
            float near = 0f, chase = 0f;
            foreach (var e in Enemy.All)
            {
                if (e == null || e.Passive) continue;
                float d = Vector3.Distance(e.transform.position, player.transform.position);
                near = Mathf.Max(near, Mathf.InverseLerp(18f, 4f, d));
                if (e.Current == Enemy.State.Chase || e.Current == Enemy.State.Attack || e.Current == Enemy.State.Stunned)
                    if (d < 45f) chase = 1f;
            }
            Sfx.I.HeartTarget = Mathf.Max(near * 0.8f, chase * 0.7f);
            Sfx.I.ChaseTarget = chase;
        }

        public void Resume() { if (State == RunState.Paused) Set(RunState.Playing); }

        public void Read(string title, string body, Action done)
        {
            afterRead = done;
            ui.ShowNote(title, body);
            Set(RunState.Reading);
        }

        public void CloseRead()
        {
            if (State != RunState.Reading) return;
            ui.HideNote();
            ReadClosedFrame = Time.frameCount;
            Set(RunState.Playing);
            var a = afterRead;
            afterRead = null;
            a?.Invoke();
        }

        // ---------- предметы и этапы ----------
        public void Take(string uid, string itemId)
        {
            if (!string.IsNullOrEmpty(uid) && !Data.taken.Contains(uid)) Data.taken.Add(uid);
            if (!string.IsNullOrEmpty(itemId) && itemId != "medkit" && itemId != "battery" && !Data.items.Contains(itemId)) Data.items.Add(itemId);
            if (itemId == "flashlight") ui.Subtitle("Фонарик работает. Включить: F.", 4f);
            if (itemId == "map") ui.Subtitle("Карта острова. Открыть: M.", 4f);
            CheckStage();
        }

        public void SetFlag(string f)
        {
            if (!Data.flags.Contains(f)) Data.flags.Add(f);
            CheckStage();
        }

        void CheckStage()
        {
            int s = Data.stage;
            if (s == 0 && HasFlag("signed")) Advance(1);
            else if (s == 1 && Has("flashlight") && Has("map") && Has("list") && Has("keyB")) Advance(2);
            else if (s == 2 && HasFlag("generator") && Has("canister") && Has("keyC")) Advance(3);
            else if (s == 3 && HasFlag("truth") && Has("shedKey")) Advance(4);
            RefreshObjective();
        }

        void Advance(int stage)
        {
            Data.stage = stage;
            Save();
            if (stage == 2) ui.Banner("СЕКТОР A ПРОЙДЕН");
            if (stage == 3) ui.Banner("СЕКТОР B ПРОЙДЕН");
            if (stage == 4) { ui.Banner("БЕГИ"); StartEscape(true); }
            RefreshSpawns();
        }

        void Save()
        {
            Data.health = player.Health;
            Data.battery = player.Battery;
            Data.Write();
            ui.Saved();
        }

        void StartEscape(bool sting)
        {
            Sfx.I.SetSiren(true);
            if (sting) Sfx.I.Play("sting", 1f);
            ui.Subtitle("Сирена! Они знают. К лодочному сараю на юге!", 6f);
        }

        public void RefreshSpawns()
        {
            var warden = Enemy.All.Find(e => e != null && e.Kind == EnemyKind.Warden);
            if (Data.stage >= 4 && warden != null) warden.Hunt();
            foreach (var s in spawns)
            {
                // Смотритель на острове один: старый просто переходит к охоте
                if (warden != null && s.kind == EnemyKind.Warden) continue;
                bool alive = Data.stage >= s.stageMin && Data.stage <= s.stageMax && (!s.onBoat || boatStarted);
                if (alive) s.Spawn();
                else if (s.enemy != null && Vector3.Distance(s.enemy.transform.position, player.transform.position) > 12f)
                {
                    Destroy(s.enemy.gameObject);
                    s.enemy = null;
                }
            }
        }

        public void OnBoatStarted()
        {
            boatStarted = true;
            RefreshSpawns();
            RefreshObjective();
            Noise.Emit(player.transform.position, 70f);
        }

        string Mark(bool done, string text) => (done ? "<color=#7E9B78>✓ " : "<color=#D8D2C0>•  ") + text + "</color>\n";

        public void RefreshObjective()
        {
            string t = "", b = "";
            switch (Data.stage)
            {
                case 0: t = "ПРИСТАНЬ"; b = Mark(false, "Расписаться в журнале"); break;
                case 1:
                    t = "СЕКТОР A: главный корпус";
                    b = Mark(Has("flashlight"), "Найти фонарик") + Mark(Has("map"), "Найти карту острова") + Mark(Has("list"), "Найти список пациентов") + Mark(Has("keyB"), "Найти ключ от сектора B");
                    break;
                case 2:
                    t = "СЕКТОР B: западный корпус";
                    b = Mark(Has("fuse"), "Найти предохранитель") + Mark(HasFlag("generator"), "Запустить генератор") + Mark(Has("canister"), "Найти канистру топлива") + Mark(Has("keyC"), "Найти ключ от сектора C");
                    break;
                case 3:
                    t = "СЕКТОР C: старый форт";
                    b = Mark(HasFlag("truth"), "Найти палату 67 в подвале") + Mark(Has("shedKey"), "Найти ключ от лодочного сарая");
                    break;
                default:
                    var boat = FindAnyObjectByType<BoatItem>();
                    t = "ПОБЕГ";
                    b = Mark(HasFlag("open_shed"), "Добраться до лодочного сарая на юге") + Mark(boatStarted, "Завести лодку");
                    if (boatStarted) b += Mark(false, boat != null && boat.Warming ? "Продержаться, пока греется мотор" : "Уплыть с острова");
                    if (!Has("journal")) b += "<color=#8C8778>Необязательно: забрать журнал с пристани</color>\n";
                    break;
            }
            if (DocumentCount > 0) b += "<color=#8C8778>Документы: " + DocumentCount + " из " + DocumentsTotal + "</color>";
            ui.SetObjective(t, b);
        }

        // ---------- конец игры ----------
        public void Died()
        {
            if (State != RunState.Playing) return;
            Sfx.I.Play("sting", 0.8f);
            Quiet();
            Set(RunState.Dead);
            ui.ShowEnd("ВЫ ПОГИБЛИ", "Игра начнётся с последнего сохранения.", true);
        }

        void Quiet()
        {
            Sfx.I.ChaseTarget = 0f;
            Sfx.I.HeartTarget = 0f;
            Sfx.I.SetSiren(false);
        }

        public void CaughtByNurse()
        {
            if (State != RunState.Playing) return;
            Quiet();
            Set(RunState.Ended);
            StartCoroutine(NurseEnding());
        }

        IEnumerator NurseEnding()
        {
            player.Frozen = true;
            player.flashlight.enabled = false;
            yield return ui.FadeRoutine(0f, 1f, 1.2f);
            for (int i = 0; i < 6; i++) { Sfx.I.Play("heels" + i % 2, 0.3f + i * 0.1f); yield return new WaitForSeconds(0.62f); }
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
            endingRoom.SetActive(true);
            var cam = player.cam.transform;
            cam.SetParent(null);
            cam.SetPositionAndRotation(endingCamera.position, endingCamera.rotation);
            player.cam.fieldOfView = 58f;
            StartCoroutine(ui.FadeRoutine(1f, 0f, 3f));
            ui.Subtitle("Медсестра: «Вы проснулись. Хорошо. Не двигайтесь.»", 5f);
            Sfx.I.HeartTarget = 1f;
            var lookB = Quaternion.LookRotation(endingLookAt.position - cam.position);
            for (float t = 0f; t < 11f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 3f) / 4f);
                cam.rotation = Quaternion.Slerp(endingCamera.rotation, lookB, k) * Quaternion.Euler(Mathf.Sin(t * 1.3f) * 1.5f, Mathf.Sin(t * 0.9f) * 2f, Mathf.Sin(t * 0.7f) * 2f);
                if (t > 6f && t < 6.05f) ui.Subtitle("На браслете номер. 67.", 4f);
                yield return null;
            }
            Sfx.I.HeartTarget = 0f;
            Sfx.I.Play("inject", 0.9f);
            yield return ui.FadeRoutine(0f, 1f, 1.5f);
            ui.ShowEnd("ПАЦИЕНТ 67", "Лечение продолжается. Больше вас никто не искал.\n\nКонцовка 1 из 3", true);
        }

        public void Escape(BoatItem boat)
        {
            if (State != RunState.Playing) return;
            Quiet();
            Set(RunState.Ended);
            StartCoroutine(EscapeEnding(boat));
        }

        IEnumerator EscapeEnding(BoatItem boat)
        {
            player.Frozen = true;
            yield return ui.FadeRoutine(0f, 1f, 0.7f);
            foreach (var e in Enemy.All.ToArray()) if (e != null) Destroy(e.gameObject);
            player.flashlight.enabled = false;
            var cam = player.cam.transform;
            cam.SetParent(boat.seat, false);
            cam.localPosition = Vector3.zero;
            cam.localRotation = Quaternion.identity;
            StartCoroutine(ui.FadeRoutine(1f, 0f, 2f));
            var start = boat.transform.position;
            var dir = boat.transform.forward;
            for (float t = 0f; t < 15f; t += Time.deltaTime)
            {
                boat.transform.position = start + dir * (0.5f * 0.9f * t * t * 0.5f + t * 0.8f) + Vector3.up * Mathf.Sin(t * 1.6f) * 0.12f;
                cam.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.2f) * 1.6f, Mathf.Lerp(0f, 180f, Mathf.SmoothStep(0f, 1f, (t - 2.5f) / 4f)), Mathf.Sin(t * 0.9f) * 1.8f);
                yield return null;
            }
            yield return ui.FadeRoutine(0f, 1f, 2f);
            if (DocumentCount >= DocumentsTotal && Has("journal"))
                ui.ShowEnd("ПРАВДА", "Пять документов и журнал с шестьюдесятью семью именами.\nЧерез три дня на остров высадилась полиция. Живых пациентов вывезли на материк.\n\nКонцовка 3 из 3", false);
            else
                ui.ShowEnd("ПОБЕГ", "Вам никто не поверил: доказательств не было.\nА кому-то на материке пришло письмо:\n«На острове пропал пациент 68».\n\nКонцовка 2 из 3. Для лучшей концовки найдите 5 документов и заберите журнал.", false);
        }
    }
}
