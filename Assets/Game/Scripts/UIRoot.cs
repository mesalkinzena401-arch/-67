using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace P67
{
    /// <summary>Весь интерфейс. Собирается кодом при запуске.</summary>
    public class UIRoot : MonoBehaviour
    {
        static readonly Color Ink = new Color(0.035f, 0.045f, 0.050f);
        static readonly Color Bone = new Color(0.85f, 0.82f, 0.74f);
        static readonly Color Dim = new Color(0.55f, 0.53f, 0.47f);
        static readonly Color Blood = new Color(0.55f, 0.07f, 0.05f);
        static readonly Color PaperC = new Color(0.78f, 0.73f, 0.60f);

        Font font;
        RectTransform root;
        GameObject hud, title, pause, settings, note, end, map;
        Text prompt, objTitle, objBody, subtitle, saved, toast, banner, noteTitle, noteBody, endTitle, endBody, bagText;
        Image fade, hurt, barTop, barBottom, batteryBar, healthBar;
        Button continueButton, endMain;
        Text endMainText;
        RectTransform marker;
        Coroutine subRoutine, savedRoutine, toastRoutine, bannerRoutine, hurtRoutine;
        bool settingsFromPause;

        public bool MapOpen => map != null && map.activeSelf;

        void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 10;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920f, 1080f);
            sc.matchWidthOrHeight = 0.5f;
            root = (RectTransform)go.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.transform.SetParent(transform, false);
                es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            hurt = Img("Hurt", root, new Color(0.45f, 0f, 0f, 0f));
            Stretch(hurt.rectTransform);
            BuildHud();
            BuildMap();
            BuildNote();
            fade = Img("Fade", root, Color.black);
            Stretch(fade.rectTransform);
            BuildCinema();
            BuildTitle();
            BuildPause();
            BuildSettings();
            BuildEnd();
        }

        // ---------- детали ----------
        static void Stretch(RectTransform r, float m = 0f)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(m, m); r.offsetMax = new Vector2(-m, -m);
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        Image Img(string n, Transform p, Color col)
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Image));
            g.transform.SetParent(p, false);
            var i = g.GetComponent<Image>();
            i.color = col;
            i.raycastTarget = false;
            return i;
        }

        Text Txt(string n, Transform p, int size, Color col, TextAnchor align, FontStyle style = FontStyle.Normal)
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Text));
            g.transform.SetParent(p, false);
            var t = g.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.color = col; t.alignment = align; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            return t;
        }

        Text Shadowed(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.85f);
            s.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        GameObject Panel(string n, Color col)
        {
            var i = Img(n, root, col);
            Stretch(i.rectTransform);
            i.raycastTarget = col.a > 0f;
            return i.gameObject;
        }

        Button Btn(Transform p, string text, Vector2 anchor, Vector2 pos, Action click, out Text label)
        {
            var i = Img("Button_" + text, p, new Color(1f, 1f, 1f, 1f));
            i.raycastTarget = true;
            Place(i.rectTransform, anchor, new Vector2(0f, 0.5f), pos, new Vector2(520f, 58f));
            var b = i.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = new Color(0f, 0f, 0f, 0f);
            cb.highlightedColor = new Color(0.55f, 0.07f, 0.05f, 0.55f);
            cb.selectedColor = new Color(0f, 0f, 0f, 0f);
            cb.pressedColor = new Color(0.55f, 0.07f, 0.05f, 0.9f);
            cb.disabledColor = new Color(0f, 0f, 0f, 0f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            label = Txt("Label", i.transform, 34, Bone, TextAnchor.MiddleLeft);
            label.text = text;
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(18f, 0f);
            b.onClick.AddListener(() => { if (Sfx.I != null) Sfx.I.Play("click", 0.6f); click(); });
            return b;
        }

        Image Bar(Transform p, Vector2 pos, Color col, string label)
        {
            var bg = Img("Bar_" + label, p, new Color(0f, 0f, 0f, 0.45f));
            Place(bg.rectTransform, Vector2.zero, Vector2.zero, pos, new Vector2(210f, 7f));
            var f = Img("Fill", bg.transform, col);
            f.rectTransform.anchorMin = Vector2.zero; f.rectTransform.anchorMax = Vector2.one;
            f.rectTransform.offsetMin = f.rectTransform.offsetMax = Vector2.zero;
            f.rectTransform.pivot = new Vector2(0f, 0.5f);
            var t = Txt("Label", bg.transform, 17, Dim, TextAnchor.LowerLeft);
            Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(0f, 2f), new Vector2(210f, 22f));
            t.text = label;
            return f;
        }

        // ---------- экраны ----------
        void BuildHud()
        {
            hud = new GameObject("HUD", typeof(RectTransform));
            hud.transform.SetParent(root, false);
            Stretch((RectTransform)hud.transform);
            var dot = Img("Dot", hud.transform, new Color(1f, 1f, 1f, 0.35f));
            Place(dot.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(4f, 4f));
            prompt = Shadowed(Txt("Prompt", hud.transform, 28, Bone, TextAnchor.MiddleCenter));
            Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(1000f, 44f));
            objTitle = Shadowed(Txt("ObjectiveTitle", hud.transform, 25, Bone, TextAnchor.UpperLeft, FontStyle.Bold));
            Place(objTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -38f), new Vector2(760f, 34f));
            objBody = Shadowed(Txt("Objective", hud.transform, 23, Bone, TextAnchor.UpperLeft));
            objBody.lineSpacing = 1.15f;
            Place(objBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -76f), new Vector2(760f, 300f));
            healthBar = Bar(hud.transform, new Vector2(44f, 85f), Blood, "Здоровье");
            batteryBar = Bar(hud.transform, new Vector2(44f, 40f), new Color(0.72f, 0.62f, 0.30f), "Фонарик");
            subtitle = Shadowed(Txt("Subtitle", root, 31, Bone, TextAnchor.LowerCenter));
            Place(subtitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1300f, 130f));
            saved = Shadowed(Txt("Saved", root, 24, Bone, TextAnchor.UpperRight));
            Place(saved.rectTransform, Vector2.one, Vector2.one, new Vector2(-44f, -38f), new Vector2(500f, 40f));
            toast = Shadowed(Txt("Toast", hud.transform, 25, new Color(0.80f, 0.74f, 0.52f), TextAnchor.UpperRight));
            Place(toast.rectTransform, Vector2.one, Vector2.one, new Vector2(-44f, -82f), new Vector2(800f, 40f));
            banner = Shadowed(Txt("Banner", root, 66, Bone, TextAnchor.MiddleCenter, FontStyle.Bold));
            Place(banner.rectTransform, new Vector2(0.5f, 0.68f), Vector2.one * 0.5f, Vector2.zero, new Vector2(1500f, 100f));
            subtitle.text = saved.text = toast.text = banner.text = "";
        }

        Text caption, skip;

        void BuildCinema()
        {
            barTop = Img("BarTop", root, Color.black);
            barTop.rectTransform.anchorMin = new Vector2(0f, 0.88f); barTop.rectTransform.anchorMax = Vector2.one;
            barBottom = Img("BarBottom", root, Color.black);
            barBottom.rectTransform.anchorMin = Vector2.zero; barBottom.rectTransform.anchorMax = new Vector2(1f, 0.12f);
            foreach (var b in new[] { barTop, barBottom }) b.rectTransform.offsetMin = b.rectTransform.offsetMax = Vector2.zero;
            caption = Shadowed(Txt("Caption", root, 34, Bone, TextAnchor.LowerLeft));
            Place(caption.rectTransform, Vector2.zero, Vector2.zero, new Vector2(120f, 260f), new Vector2(900f, 100f));
            skip = Txt("Skip", root, 22, Dim, TextAnchor.LowerRight);
            Place(skip.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 44f), new Vector2(600f, 30f));
            skip.text = "Пробел   Пропустить";
            subtitle.transform.SetAsLastSibling();
            Cinema(false);
        }

        /// <summary>Чёрные полосы и подсказка кат-сцены.</summary>
        public void Cinema(bool on)
        {
            barTop.gameObject.SetActive(on); barBottom.gameObject.SetActive(on); skip.gameObject.SetActive(on);
            caption.text = "";
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, on ? 150f : 120f);
            if (!on) { if (subRoutine != null) StopCoroutine(subRoutine); subtitle.text = ""; }
        }

        public void Caption(string t) => caption.text = t;

        void BuildMap()
        {
            map = Panel("Map", new Color(0f, 0f, 0f, 0.72f));
            var g = new GameObject("Paper", typeof(RectTransform), typeof(RawImage));
            g.transform.SetParent(map.transform, false);
            var img = g.GetComponent<RawImage>();
            img.texture = Resources.Load<Texture2D>("IslandMap");
            if (img.texture == null) img.color = PaperC;
            var r = img.rectTransform;
            Place(r, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, new Vector2(940f, 940f));
            void Label(string text, float x, float z)
            {
                var t = Txt("L_" + text, r, 23, new Color(0.16f, 0.10f, 0.06f), TextAnchor.MiddleCenter, FontStyle.Bold);
                Place(t.rectTransform, MapPos(x, z), Vector2.one * 0.5f, Vector2.zero, new Vector2(320f, 34f));
                t.text = text;
            }
            Label("Сектор A", 0f, 24f); Label("Сектор B", -150f, 52f); Label("Сектор C", 10f, 192f);
            Label("Маяк", 196f, 32f); Label("Пристань", -62f, -238f); Label("Лодочный сарай", 104f, -240f);
            Label("Кладбище", 92f, 112f); Label("Болото", -72f, 92f); Label("Домики", -86f, -92f);
            var m = Txt("Marker", r, 40, new Color(0.62f, 0.05f, 0.03f), TextAnchor.MiddleCenter, FontStyle.Bold);
            m.text = "×";
            marker = m.rectTransform;
            marker.sizeDelta = new Vector2(50f, 50f);
            map.SetActive(false);
        }

        static Vector2 MapPos(float x, float z) => new Vector2((x + 300f) / 600f, (z + 300f) / 600f);

        void BuildNote()
        {
            note = Panel("Note", new Color(0f, 0f, 0f, 0.75f));
            var p = Img("Paper", note.transform, PaperC);
            Place(p.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, 20f), new Vector2(860f, 860f));
            p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -0.8f);
            var ink = new Color(0.13f, 0.10f, 0.08f);
            noteTitle = Txt("Title", p.transform, 38, ink, TextAnchor.UpperLeft, FontStyle.Bold);
            Place(noteTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -62f), new Vector2(720f, 100f));
            noteBody = Txt("Body", p.transform, 29, ink, TextAnchor.UpperLeft);
            noteBody.lineSpacing = 1.2f;
            Place(noteBody.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -170f), new Vector2(720f, 640f));
            var h = Shadowed(Txt("Hint", note.transform, 25, Dim, TextAnchor.LowerCenter));
            Place(h.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(800f, 40f));
            h.text = "E   Закрыть";
            note.SetActive(false);
        }

        void BuildTitle()
        {
            title = Panel("TitleScreen", new Color(0f, 0f, 0f, 0f));
            var side = Img("Shade", title.transform, new Color(Ink.r, Ink.g, Ink.b, 0.66f));
            side.rectTransform.anchorMin = Vector2.zero; side.rectTransform.anchorMax = new Vector2(0.44f, 1f);
            side.rectTransform.offsetMin = side.rectTransform.offsetMax = Vector2.zero;
            var line = Img("Line", title.transform, Blood);
            Place(line.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, 128f), new Vector2(150f, 4f));
            var t = Shadowed(Txt("Name", title.transform, 104, Bone, TextAnchor.LowerLeft, FontStyle.Bold));
            Place(t.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(116f, 142f), new Vector2(900f, 130f));
            t.text = "ПАЦИЕНТ 67";
            continueButton = Btn(title.transform, "Продолжить", new Vector2(0f, 0.5f), new Vector2(102f, 60f), () => Game.I.Continue(), out var cl);
            continueButton.interactable = SaveData.Exists;
            if (!SaveData.Exists) cl.color = new Color(Dim.r, Dim.g, Dim.b, 0.5f);
            Btn(title.transform, "Новая игра", new Vector2(0f, 0.5f), new Vector2(102f, -6f), () => Game.I.NewGame(), out _);
            Btn(title.transform, "Настройки", new Vector2(0f, 0.5f), new Vector2(102f, -72f), () => OpenSettings(false), out _);
            Btn(title.transform, "Выход", new Vector2(0f, 0.5f), new Vector2(102f, -138f), Quit, out _);
            var help = Txt("Help", title.transform, 22, Dim, TextAnchor.LowerLeft);
            help.lineSpacing = 1.25f;
            Place(help.rectTransform, Vector2.zero, Vector2.zero, new Vector2(120f, 60f), new Vector2(900f, 150f));
            help.text = "WASD ходьба     Shift бег     Пробел прыжок     Ctrl присесть\nE взаимодействие     F фонарик     M карта\nБег и хлопки дверей слышат. Оружия у вас нет.";
            title.SetActive(false);
        }

        void BuildPause()
        {
            pause = Panel("Pause", new Color(Ink.r, Ink.g, Ink.b, 0.84f));
            var t = Txt("Name", pause.transform, 62, Bone, TextAnchor.LowerLeft, FontStyle.Bold);
            Place(t.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(120f, 130f), new Vector2(800f, 80f));
            t.text = "ПАУЗА";
            Btn(pause.transform, "Продолжить", new Vector2(0f, 0.5f), new Vector2(102f, 60f), () => Game.I.Resume(), out _);
            Btn(pause.transform, "Последнее сохранение", new Vector2(0f, 0.5f), new Vector2(102f, -6f), () => Game.I.Continue(), out _);
            Btn(pause.transform, "Настройки", new Vector2(0f, 0.5f), new Vector2(102f, -72f), () => OpenSettings(true), out _);
            Btn(pause.transform, "Главное меню", new Vector2(0f, 0.5f), new Vector2(102f, -138f), () => Game.I.ToTitle(), out _);
            bagText = Txt("Bag", pause.transform, 27, Bone, TextAnchor.UpperLeft);
            bagText.lineSpacing = 1.3f;
            Place(bagText.rectTransform, new Vector2(0.55f, 0.5f), new Vector2(0f, 1f), new Vector2(0f, 200f), new Vector2(700f, 600f));
            pause.SetActive(false);
        }

        void BuildSettings()
        {
            settings = Panel("Settings", new Color(Ink.r, Ink.g, Ink.b, 0.95f));
            var t = Txt("Name", settings.transform, 62, Bone, TextAnchor.LowerLeft, FontStyle.Bold);
            Place(t.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(120f, 200f), new Vector2(800f, 80f));
            t.text = "НАСТРОЙКИ";
            Slide("Громкость", 130f, GameSettings.Volume, v => GameSettings.Volume = v);
            Slide("Чувствительность мыши", 40f, GameSettings.Mouse, v => GameSettings.Mouse = v);
            Slide("Яркость", -50f, GameSettings.Brightness, v => GameSettings.Brightness = v);
            Btn(settings.transform, "Назад", new Vector2(0f, 0.5f), new Vector2(102f, -150f), () =>
            {
                PlayerPrefs.Save();
                settings.SetActive(false);
                if (settingsFromPause) pause.SetActive(true); else title.SetActive(true);
            }, out _);
            settings.SetActive(false);
        }

        void Slide(string label, float y, float value, Action<float> set)
        {
            var t = Txt("L_" + label, settings.transform, 29, Bone, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, y), new Vector2(460f, 40f));
            t.text = label;
            var bg = Img("Slider_" + label, settings.transform, new Color(1f, 1f, 1f, 0.14f));
            bg.raycastTarget = true;
            Place(bg.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(600f, y), new Vector2(460f, 14f));
            var fill = Img("Fill", bg.transform, Blood);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            var handle = Img("Handle", bg.transform, Bone);
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(16f, 22f);
            var s = bg.gameObject.AddComponent<Slider>();
            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.SetValueWithoutNotify(value);
            s.onValueChanged.AddListener(v => set(v));
        }

        void BuildEnd()
        {
            end = Panel("End", new Color(0f, 0f, 0f, 0.93f));
            endTitle = Txt("Title", end.transform, 96, Blood, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(endTitle.rectTransform, new Vector2(0.5f, 0.68f), Vector2.one * 0.5f, Vector2.zero, new Vector2(1600f, 130f));
            endBody = Txt("Body", end.transform, 32, Bone, TextAnchor.UpperCenter);
            endBody.lineSpacing = 1.3f;
            Place(endBody.rectTransform, new Vector2(0.5f, 0.57f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1300f, 340f));
            endMain = Btn(end.transform, "Продолжить", new Vector2(0.5f, 0.2f), new Vector2(-260f, 40f), () => { if (endContinues) Game.I.Continue(); else Game.I.NewGame(); }, out endMainText);
            endMainText.alignment = TextAnchor.MiddleCenter;
            Btn(end.transform, "Главное меню", new Vector2(0.5f, 0.2f), new Vector2(-260f, -30f), () => Game.I.ToTitle(), out var l2);
            l2.alignment = TextAnchor.MiddleCenter;
            end.SetActive(false);
        }

        bool endContinues;

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void OpenSettings(bool fromPause)
        {
            settingsFromPause = fromPause;
            title.SetActive(false);
            pause.SetActive(false);
            settings.SetActive(true);
        }

        // ---------- управление ----------
        public void OnState(RunState s)
        {
            hud.SetActive(s == RunState.Playing);
            title.SetActive(s == RunState.Title);
            pause.SetActive(s == RunState.Paused);
            settings.SetActive(false);
            if (s != RunState.Playing) map.SetActive(false);
            if (s != RunState.Dead && s != RunState.Ended) end.SetActive(false);
            if (s == RunState.Paused) bagText.text = Bag();
        }

        string Bag()
        {
            var g = Game.I;
            string t = "<b>ПРИ СЕБЕ</b>\n";
            void Add(string id, string n) { if (g.Has(id)) t += n + "\n"; }
            Add("flashlight", "Фонарик"); Add("map", "Карта острова"); Add("list", "Список: 66 пациентов");
            Add("officeKey", "Ключ от кабинета главврача"); Add("keyB", "Ключ от сектора B"); Add("fuse", "Предохранитель");
            Add("canister", "Канистра топлива"); Add("keyC", "Ключ от сектора C"); Add("shedKey", "Ключ от лодочного сарая"); Add("journal", "Журнал приёма");
            return t + "\nДокументы: " + g.DocumentCount + " из " + Game.DocumentsTotal;
        }

        public void SetPrompt(string t) { if (prompt.text != t) prompt.text = t; }
        public void SetObjective(string t, string b) { objTitle.text = t; objBody.text = b; }

        public void ShowNote(string t, string b) { noteTitle.text = t; noteBody.text = b; note.SetActive(true); }
        public void HideNote() => note.SetActive(false);
        public void ToggleMap() => map.SetActive(!map.activeSelf);

        public void Subtitle(string t, float seconds) => Restart(ref subRoutine, Timed(subtitle, t, seconds));
        public void Toast(string t) => Restart(ref toastRoutine, Timed(toast, t, 3f));
        public void Saved() => Restart(ref savedRoutine, Timed(saved, "Сохранено", 2.5f));
        public void Banner(string t) => Restart(ref bannerRoutine, BannerRoutine(t));
        public void Hurt() => Restart(ref hurtRoutine, HurtRoutine());

        void Restart(ref Coroutine c, IEnumerator r) { if (c != null) StopCoroutine(c); c = StartCoroutine(r); }

        IEnumerator Timed(Text t, string text, float seconds)
        {
            t.text = text;
            var c = t.color;
            for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / 0.2f) { t.color = new Color(c.r, c.g, c.b, a); yield return null; }
            t.color = new Color(c.r, c.g, c.b, 1f);
            yield return new WaitForSecondsRealtime(seconds);
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.4f) { t.color = new Color(c.r, c.g, c.b, a); yield return null; }
            t.text = "";
            t.color = new Color(c.r, c.g, c.b, 1f);
        }

        IEnumerator BannerRoutine(string text)
        {
            banner.text = text;
            for (float a = 0f; a < 1f; a += Time.unscaledDeltaTime / 0.35f)
            {
                float e = 1f - Mathf.Pow(1f - a, 3f);
                banner.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, e);
                banner.color = new Color(Bone.r, Bone.g, Bone.b, e);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(2.2f);
            for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.6f) { banner.color = new Color(Bone.r, Bone.g, Bone.b, a); yield return null; }
            banner.text = "";
        }

        IEnumerator HurtRoutine()
        {
            for (float a = 0.55f; a > 0f; a -= Time.unscaledDeltaTime * 0.9f) { hurt.color = new Color(0.45f, 0f, 0f, a); yield return null; }
            hurt.color = new Color(0.45f, 0f, 0f, 0f);
        }

        public void Fade(float a, float b, float time) => StartCoroutine(FadeRoutine(a, b, time));

        public IEnumerator FadeRoutine(float a, float b, float time)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / time)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(a, b, t));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, b);
        }

        /// <summary>Убирает временные надписи, чтобы они не накладывались на экран конца игры.</summary>
        void ClearTransient()
        {
            foreach (var c in new[] { subRoutine, savedRoutine, toastRoutine, bannerRoutine }) if (c != null) StopCoroutine(c);
            subtitle.text = saved.text = toast.text = banner.text = "";
        }

        public void ShowEnd(string t, string b, bool continues)
        {
            ClearTransient();
            endContinues = continues;
            endTitle.text = t;
            endBody.text = b;
            endMainText.text = continues ? "Последнее сохранение" : "Новая игра";
            end.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.player == null || g.State != RunState.Playing) return;
            var p = g.player;
            healthBar.rectTransform.anchorMax = new Vector2(Mathf.MoveTowards(healthBar.rectTransform.anchorMax.x, p.Health / 100f, Time.deltaTime * 1.5f), 1f);
            batteryBar.rectTransform.anchorMax = new Vector2(p.Battery / 100f, 1f);
            batteryBar.transform.parent.gameObject.SetActive(g.Has("flashlight"));
            if (MapOpen)
            {
                var a = MapPos(p.transform.position.x, p.transform.position.z);
                marker.anchorMin = marker.anchorMax = a;
                marker.anchoredPosition = Vector2.zero;
            }
        }
    }
}
