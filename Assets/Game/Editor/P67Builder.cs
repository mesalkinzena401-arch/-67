using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace P67.EditorTools
{
    /// <summary>
    /// Собирает всю игру: материалы, остров, здания, предметы, врагов и сцену.
    /// Меню: Пациент 67 -> Создать игру.
    /// </summary>
    public static class P67Builder
    {
        const string Root = "Assets/Game";
        const string Gen = Root + "/Generated";
        public const string ScenePath = Root + "/Island.unity";
        const int Dyn = 8;   // слой предметов и дверей, его не учитывает навигация
        const float Cell = 3f;

        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, GameObject> props = new Dictionary<string, GameObject>();
        static float front = 1f;
        static Transform world;
        static System.Random rnd;
        static StringBuilder report;

        [InitializeOnLoadMethod]
        static void AskOnce()
        {
            EditorApplication.delayCall += () =>
            {
                if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (File.Exists(ScenePath) || SessionState.GetBool("p67_asked", false)) return;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/Props.fbx") == null) return;
                SessionState.SetBool("p67_asked", true);
                if (EditorUtility.DisplayDialog("Пациент 67", "Файлы игры загружены. Собрать остров и сцену сейчас? Это займёт 1-3 минуты.", "Собрать", "Позже")) BuildAll();
            };
        }

        [MenuItem("Пациент 67/Создать игру (остров и сцена)", priority = 0)]
        public static void BuildAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Сначала остановите игру."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            report = new StringBuilder("Пациент 67: отчёт о сборке " + DateTime.Now + "\n");
            try
            {
                rnd = new System.Random(67);
                Step("Материалы", 0.05f); Folder(Gen); LoadMaterials();
                Step("Персонажи", 0.12f); Patient67CharacterSetup.BuildPrefabs();
                Step("Предметы", 0.18f); LoadProps();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                world = new GameObject("World").transform;
                Step("Рельеф острова", 0.25f); BuildTerrain();
                Step("Здания", 0.40f); BuildPlaces();
                Step("Лес", 0.55f); BuildNature();
                Step("Море и погода", 0.65f); var sys = BuildSystems();
                Step("Карта", 0.70f); BuildMapImage();
                Step("Навигация врагов", 0.75f); BuildNavigation(sys);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                PlayerSettings.runInBackground = true;
                AssetDatabase.SaveAssets();
                Step("Проверка", 0.92f); Check();
                report.AppendLine("ГОТОВО");
                Debug.Log("Пациент 67: игра собрана. Нажмите Play.");
            }
            catch (Exception e)
            {
                report.AppendLine("ОШИБКА: " + e);
                Debug.LogException(e);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/P67Report.txt", report.ToString());
            }
        }

        static void Step(string text, float p)
        {
            report.AppendLine("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + text);
            EditorUtility.DisplayProgressBar("Пациент 67", text, p);
        }

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static T Save<T>(T asset, string file) where T : UnityEngine.Object
        {
            string p = Gen + "/" + file;
            AssetDatabase.DeleteAsset(p);
            AssetDatabase.CreateAsset(asset, p);
            return asset;
        }

        // ================= материалы =================
        static void LoadMaterials()
        {
            mats.Clear();
            Folder(Root + "/Materials");
            foreach (var n in new[] { "Plaster", "PaintGreen", "TileFloor", "TileWall", "Concrete", "Brick", "Wood", "MetalRust", "MetalPaint", "Rock", "Grass", "Dirt", "Sand", "Bark", "Fabric", "Roof", "Paper", "Birch" })
            {
                float s = n == "TileFloor" ? 0.48f : n == "TileWall" ? 0.52f : n == "PaintGreen" ? 0.38f : n.StartsWith("Metal") ? 0.36f : n == "Rock" || n == "Concrete" ? 0.24f : n == "Roof" ? 0.35f : 0.12f;
                Lit(n, Color.white, s, n.StartsWith("Metal") ? 0.25f : 0f, n);
            }
            Lit("Red", new Color(0.36f, 0.035f, 0.025f), 0.35f, 0f);
            Lit("Dark", new Color(0.035f, 0.035f, 0.04f), 0.35f, 0f);
            Lit("White", new Color(0.50f, 0.50f, 0.45f), 0.45f, 0f);
            Lit("Glass", new Color(0.20f, 0.26f, 0.25f), 0.92f, 0.1f);
            Lit("Brass", new Color(0.46f, 0.33f, 0.12f), 0.60f, 0.8f);
            Lit("Yellow", new Color(0.50f, 0.38f, 0.05f), 0.35f, 0f);
            var bulb = Lit("Bulb", new Color(0.9f, 0.8f, 0.6f), 0.5f, 0f);
            bulb.EnableKeyword("_EMISSION");
            bulb.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            bulb.SetColor("_EmissionColor", new Color(3.4f, 2.6f, 1.6f));
            Lit("Gore", new Color(0.055f, 0.006f, 0.005f), 0.88f, 0f);
            Lit("Sheet", new Color(0.36f, 0.34f, 0.29f), 0.10f, 0f, "Fabric");
            Lit("BagCloth", new Color(0.045f, 0.050f, 0.045f), 0.55f, 0f);
            Lit("Wax", new Color(0.52f, 0.46f, 0.34f), 0.45f, 0f);
            Lit("LampGreen", new Color(0.02f, 0.13f, 0.06f), 0.85f, 0f);
            Lit("Cork", new Color(0.26f, 0.16f, 0.08f), 0.05f, 0f);
            Lit("Book1", new Color(0.16f, 0.035f, 0.03f), 0.25f, 0f); Lit("Book2", new Color(0.03f, 0.07f, 0.05f), 0.25f, 0f); Lit("Book3", new Color(0.18f, 0.125f, 0.06f), 0.2f, 0f);
            Lit("Curtain", new Color(0.12f, 0.022f, 0.022f), 0.08f, 0f);
            var flame = Lit("Flame", new Color(1f, 0.6f, 0.2f), 0f, 0f);
            flame.EnableKeyword("_EMISSION"); flame.SetColor("_EmissionColor", new Color(5f, 2.4f, 0.7f));
            foreach (var n in new[] { "Writing67", "WritingBack", "WritingRun", "Blood1", "BloodDrag", "BloodSplat", "Hands", "Papers", "Cobweb" })
            {
                bool wet = n.StartsWith("Blood") || n == "Hands";
                var m = Lit(n, Color.white, wet ? 0.72f : 0.08f, 0f, n);
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.4f); m.SetFloat("_Cull", 0f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.SetOverrideTag("RenderType", "TransparentCutout");
                m.renderQueue = (int)RenderQueue.AlphaTest;
                m.enableInstancing = true;
            }
            Leaf("GrassTuft", 1f, 0.13f, 0.38f, new Color(0.92f, 0.95f, 0.90f)); Leaf("PineBranch", 0f, 0.14f, 0.36f, new Color(0.95f, 1.05f, 1.0f)); Leaf("Twigs", 0f, 0.10f, 0.33f, Color.white); Leaf("Fern", 1f, 0.10f, 0.4f, Color.white); Leaf("Bush", 1f, 0.09f, 0.4f, Color.white);
            var w = Asset("Water", "P67/Sea");
            w.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Water_N.png"));
            w.SetTexture("_Foam", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Foam.png"));
            w.renderQueue = (int)RenderQueue.Transparent - 50;
            EditorUtility.SetDirty(w);
            Asset("NightSky", "P67/Sky");
            foreach (var sn in new[] { "P67/Foliage", "P67/Sea", "P67/Sky" })
                foreach (var msg in ShaderUtil.GetShaderMessages(Shader.Find(sn))) report.AppendLine("  шейдер " + sn + ": " + msg.severity + " " + msg.message + " строка " + msg.line);
            var fw = Lit("FloodWater", new Color(0.012f, 0.016f, 0.015f), 0.86f, 0f);
            fw.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Water_N.png"));
            fw.SetTextureScale("_BaseMap", Vector2.one * 3f); fw.EnableKeyword("_NORMALMAP"); fw.SetFloat("_BumpScale", 0.10f);
            Glow("Rain", new Color(0.55f, 0.65f, 0.78f, 0.17f), false);
            var rain = M("Rain");
            rain.SetFloat("_CameraFadingEnabled", 1f); rain.SetFloat("_CameraNearFadeDistance", 1.5f); rain.SetFloat("_CameraFarFadeDistance", 5f);
            rain.SetVector("_CameraFadeParams", new Vector4(1.5f, 1f / 3.5f, 0f, 0f)); rain.EnableKeyword("_FADING_ON");
            Glow("Beam", new Color(0.75f, 0.85f, 1f, 0.012f), true);
            AssetDatabase.SaveAssets();
        }

        static Material Asset(string n, string shader)
        {
            string p = Root + "/Materials/" + n + ".mat";
            var sh = Shader.Find(shader);
            if (sh == null) throw new Exception("Не найден шейдер " + shader);
            var m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, p); }
            m.shader = sh;
            mats[n] = m;
            return m;
        }

        static void Leaf(string n, float axis, float wind, float cut, Color c)
        {
            var m = Asset(n, "P67/Foliage");
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + n + ".png");
            if (t == null) report.AppendLine("  нет текстуры " + n);
            m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", c);
            m.SetFloat("_WindAxis", axis); m.SetFloat("_WindPower", wind); m.SetFloat("_Cutoff", cut);
            m.renderQueue = (int)RenderQueue.AlphaTest; m.enableInstancing = true;
            EditorUtility.SetDirty(m);
        }

        static Material Lit(string n, Color c, float smooth, float metal, string tex = null)
        {
            var m = Asset(n, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.enableInstancing = true;
            if (tex != null)
            {
                var b = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + tex + ".png");
                if (b == null) report.AppendLine("  нет текстуры " + tex);
                m.SetTexture("_BaseMap", b);
                var nn = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + tex + "_N.png");
                if (nn != null) { m.SetTexture("_BumpMap", nn); m.EnableKeyword("_NORMALMAP"); }
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void Glow(string n, Color c, bool additive)
        {
            var m = Asset(n, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        static Material M(string n)
        {
            if (mats.TryGetValue(n, out var m) && m != null) return m;
            report.AppendLine("  нет материала " + n);
            return mats["Concrete"];
        }

        // ================= предметы =================
        static void LoadProps()
        {
            props.Clear();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Models/Props.fbx");
            if (model == null) throw new Exception("Нет файла Props.fbx");
            foreach (Transform t in model.transform) props[t.name] = t.gameObject;
            foreach (var file in new[] { "/Models/Props2.fbx", "/Models/HeroArms.fbx" })
            {
                var more = AssetDatabase.LoadAssetAtPath<GameObject>(Root + file);
                if (more == null) throw new Exception("Нет файла " + file);
                foreach (Transform t in more.transform) props[t.name] = t.gameObject;
            }
            report.AppendLine("  предметов: " + props.Count);
            var test = Spawn("Wardrobe", null);
            front = LocalBounds(test).center.z >= 0f ? 1f : -1f;
            report.AppendLine("  перед мебели: " + front + ", размер шкафа " + LocalBounds(test).size);
            UnityEngine.Object.DestroyImmediate(test);
        }

        /// <summary>Создаёт предмет: держатель с нулевым поворотом и модель внутри. Перед смотрит на +Z.</summary>
        static GameObject Spawn(string n, Transform parent)
        {
            var h = new GameObject(n);
            if (parent != null) h.transform.SetParent(parent, false);
            if (!props.TryGetValue(n, out var src)) { report.AppendLine("  нет предмета " + n); return h; }
            var g = UnityEngine.Object.Instantiate(src, h.transform);
            g.name = "Model";
            var rot = src.transform.localRotation;
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = front < 0f ? Quaternion.Euler(0f, 180f, 0f) * rot : rot;
            g.transform.localScale = src.transform.localScale;
            foreach (var r in g.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = r.sharedMaterials.Select(m => M(m == null ? "Concrete" : m.name.Split('.')[0])).ToArray();
            return h;
        }

        static Bounds LocalBounds(GameObject g)
        {
            var b = new Bounds(); bool first = true;
            var inv = g.transform.worldToLocalMatrix;
            foreach (var f in g.GetComponentsInChildren<MeshFilter>())
            {
                if (f.sharedMesh == null) continue;
                var m = inv * f.transform.localToWorldMatrix; var mb = f.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                    if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        static BoxCollider Box(GameObject g, float min = 0f, float shrink = 0f)
        {
            var b = LocalBounds(g);
            var c = g.AddComponent<BoxCollider>();
            c.center = b.center;
            var s = b.size - new Vector3(shrink, 0f, shrink);
            c.size = new Vector3(Mathf.Max(min, s.x), Mathf.Max(min, s.y), Mathf.Max(min, s.z));
            return c;
        }

        static void Layer(GameObject g, int layer) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
        static void Static(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic); }

        static GameObject MeshObject(Shell s, string n, Transform parent, bool collider = true)
        {
            var mesh = s.Build(n, out var names);
            Save(mesh, "Mesh_" + n + ".asset");
            var g = new GameObject(n, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false);
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            g.GetComponent<MeshRenderer>().sharedMaterials = names.Select(M).ToArray();
            if (collider) g.AddComponent<MeshCollider>().sharedMesh = mesh;
            Static(g);
            return g;
        }

        // ================= рельеф =================
        static Terrain terrain;

        static float Ground(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;

        static void BuildTerrain()
        {
            const int res = 513, ares = 512;
            var data = new TerrainData { heightmapResolution = res, alphamapResolution = ares, baseMapResolution = 512 };
            float range = IslandShape.MaxY - IslandShape.MinY;
            data.size = new Vector3(IslandShape.Size, range, IslandShape.Size);
            var h = new float[res, res];
            for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    float x = i / (res - 1f) * 600f - 300f, z = j / (res - 1f) * 600f - 300f;
                    h[j, i] = Mathf.Clamp01((IslandShape.Height(x, z) - IslandShape.MinY) / range);
                }
            data.SetHeights(0, 0, h);

            var layers = new TerrainLayer[4];
            string[] names = { "Grass", "Dirt", "Rock", "Sand" };
            float[] size = { 5f, 4f, 9f, 6f };
            for (int i = 0; i < 4; i++)
            {
                layers[i] = Save(new TerrainLayer
                {
                    diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + names[i] + ".png"),
                    normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + names[i] + "_N.png"),
                    tileSize = Vector2.one * size[i], normalScale = 1.2f, smoothness = i == 1 ? 0.25f : 0.08f, metallic = 0f
                }, "Layer_" + names[i] + ".terrainlayer");
            }
            data.terrainLayers = layers;
            var a = new float[ares, ares, 4];
            for (int j = 0; j < ares; j++)
                for (int i = 0; i < ares; i++)
                {
                    float u = (i + 0.5f) / ares, w = (j + 0.5f) / ares, x = u * 600f - 300f, z = w * 600f - 300f;
                    float y = data.GetInterpolatedHeight(u, w) + IslandShape.MinY, st = data.GetSteepness(u, w);
                    float nz = IslandShape.Fbm(x * 0.09f, z * 0.09f, 3);
                    float rock = Mathf.SmoothStep(0f, 1f, (st - 31f + nz * 9f) / 10f);
                    float sand = Mathf.SmoothStep(0f, 1f, (2.9f + nz * 1.2f - y) / 1.4f);
                    float path = Mathf.SmoothStep(1f, 0f, (IslandShape.PathDistance(x, z, out _) - 1.3f + nz * 1.4f) / 2.2f);
                    float yard = Mathf.SmoothStep(1f, 0f, (IslandShape.PadDistance(x, z) + nz * 5f - 1f) / 6f) * 0.65f;
                    float dirt = Mathf.Max(path, yard, Mathf.Clamp01(nz * 1.6f - 0.35f) * 0.8f);
                    float r = rock, s = (1f - r) * sand, d = (1f - r - s) * dirt;
                    a[j, i, 2] = r; a[j, i, 3] = s; a[j, i, 1] = d; a[j, i, 0] = Mathf.Max(0f, 1f - r - s - d);
                }
            Save(data, "IslandTerrain.asset");
            data.SetAlphamaps(0, 0, a);
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terrain";
            go.transform.SetParent(world, false);
            go.transform.position = new Vector3(-300f, IslandShape.MinY, -300f);
            terrain = go.GetComponent<Terrain>();
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp != null && rp.defaultTerrainMaterial != null) terrain.materialTemplate = rp.defaultTerrainMaterial;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 220f;
            terrain.drawInstanced = true;
        }

        // ================= здания =================
        class Placed { public FloorPlan plan; public Vector3 origin; public float height; public Transform root; public string name; }
        static readonly Dictionary<string, Placed> placed = new Dictionary<string, Placed>();

        static Vector3 CellPos(Placed b, int x, int z) => b.origin + new Vector3((x + 0.5f - b.plan.W * 0.5f) * Cell, 0f, (z + 0.5f - b.plan.H * 0.5f) * Cell);

        static Placed Building(string name, FloorPlan f, Vector3 origin, float height, string outer, bool ceiling, bool gable, float zoneDown = 0f, bool roof = true, string sector = null)
        {
            var root = new GameObject(name).transform;
            root.SetParent(world, false);
            var b = new Placed { plan = f, origin = origin, height = height, root = root, name = name };
            placed[name] = b;
            var s = new Shell();
            float w = f.W * Cell, d = f.H * Cell;

            for (int x = 0; x < f.W; x++)
                for (int z = 0; z < f.H; z++)
                {
                    int r = f.RoomAt(x, z);
                    if (r < 0) continue;
                    var c = CellPos(b, x, z);
                    if (!f.holes.Contains(x + z * 100)) s.Box(c + Vector3.down * 0.15f, new Vector3(Cell, 0.3f, Cell), f.rooms[r].floor);
                    if (ceiling && !f.noCeiling.Contains(x + z * 100)) s.Box(c + Vector3.up * (height + 0.1f), new Vector3(Cell, 0.2f, Cell), f.rooms[r].high == "TileWall" ? "Plaster" : f.rooms[r].high);
                }

            for (int x = 0; x <= f.W; x++)
                for (int z = 0; z <= f.H; z++)
                {
                    if (z < f.H) Wall(s, b, x, z, true, outer);
                    if (x < f.W) Wall(s, b, x, z, false, outer);
                }

            if (ceiling && roof)
            {
                float top = origin.y + height + 0.2f;
                if (gable)
                {
                    float o = 0.7f, rise = Mathf.Min(w, d) * 0.21f; bool alongX = w >= d;
                    float hl = (alongX ? w : d) * 0.5f + o, hs = (alongX ? d : w) * 0.5f + o;
                    Vector3 P(float l, float t, float y) => new Vector3(origin.x, y, origin.z) + (alongX ? new Vector3(l, 0f, t) : new Vector3(t, 0f, -l));
                    float slope = Mathf.Atan2(rise, hs) * Mathf.Rad2Deg, len = Mathf.Sqrt(rise * rise + hs * hs);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        var mid = P(0f, k * hs * 0.5f, top + rise * 0.5f);
                        var q = (alongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f)) * Quaternion.Euler(k * slope, 0f, 0f);
                        s.Box(mid, new Vector3(hl * 2f, 0.14f, len), "Roof", q);
                        float g = hl - o;
                        var a = P(k * g, -(hs - o), top); var e = P(k * g, hs - o, top); var t = P(k * g, 0f, top + rise * (hs - o) / hs);
                        if ((k > 0) == alongX || !alongX) { s.Quad(a, t, e, e, outer); s.Quad(e, t, a, a, outer); } else { s.Quad(e, t, a, a, outer); s.Quad(a, t, e, e, outer); }
                    }
                }
                else
                {
                    s.Box(new Vector3(origin.x, top + 0.1f, origin.z), new Vector3(w + 0.5f, 0.2f, d + 0.5f), "Concrete");
                    for (float t = -w * 0.5f; t <= w * 0.5f; t += 2.2f)
                        foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(origin.x + t, top + 0.75f, origin.z + k * (d * 0.5f + 0.05f)), new Vector3(1.2f, 1.1f, 0.45f), outer);
                    for (float t = -d * 0.5f; t <= d * 0.5f; t += 2.2f)
                        foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(origin.x + k * (w * 0.5f + 0.05f), top + 0.75f, origin.z + t), new Vector3(0.45f, 1.1f, 1.2f), outer);
                }
            }
            MeshObject(s, name + "_Shell", root);

            foreach (var p in f.props) PlaceProp(b, p);
            if (ceiling && name.StartsWith("Sector")) Clutter(b);
            foreach (var i in f.items) PlaceItem(b, i);
            foreach (var r in f.rooms) PlaceLamps(b, r);
            foreach (var t in f.stairs) Flight(b, t);

            if (ceiling)
            {
                var zone = new GameObject("IndoorZone").AddComponent<IndoorZone>();
                zone.transform.SetParent(root, false);
                zone.transform.position = origin + Vector3.up * ((height - zoneDown) * 0.5f);
                zone.size = new Vector3(w, height + zoneDown + 0.4f, d);
                zone.sector = sector ?? name;
            }
            return b;
        }

        /// <summary>Несколько этажей друг над другом. Дырки в полу делает лестница нижнего этажа.</summary>
        static void Tower(string name, FloorPlan[] plans, Vector3 origin, float height, string outer, bool gable, float zoneDown = 0f)
        {
            for (int i = 0; i < plans.Length; i++)
            {
                if (i > 0)
                {
                    foreach (var t in plans[i - 1].stairs) { plans[i].holes.Add(t.x + t.z * 100); plans[i].holes.Add(t.x + (t.z + 1) * 100); }
                }
                Building(i == 0 ? name : name + "_" + (i + 1), plans[i], origin + Vector3.up * i * (height + 0.4f), height, outer, true, gable, i == 0 ? zoneDown : 0.4f, i == plans.Length - 1, name);
            }
            // перила на верхних площадках
            for (int i = 1; i < plans.Length; i++)
            {
                var b = placed[name + "_" + (i + 1)];
                foreach (var t in plans[i - 1].stairs)
                {
                    var rail = new Shell();
                    var a = CellPos(b, t.x, t.z); float side = Mathf.Sign(t.walk - t.x) * 1.44f, z0 = a.z - 1.5f, z1 = a.z + 4.5f;
                    Rail(rail, new Vector3(a.x + side, b.origin.y, z0), new Vector3(a.x + side, b.origin.y, z1));
                    if (!plans[i].stairs.Any(q => q.x == t.x && q.z == t.z)) Rail(rail, new Vector3(a.x - 1.44f, b.origin.y, z0 - 0.05f), new Vector3(a.x + 1.44f, b.origin.y, z0 - 0.05f));
                    MeshObject(rail, b.name + "_Rail" + t.x, b.root);
                }
            }
        }

        static void Rail(Shell s, Vector3 a, Vector3 b)
        {
            var d = b - a; var m = (a + b) * 0.5f; var q = Quaternion.LookRotation(d); float len = d.magnitude;
            s.Box(m + Vector3.up * 1.02f, new Vector3(0.07f, 0.07f, len + 0.07f), "Wood", q);
            s.Box(m + Vector3.up * 0.10f, new Vector3(0.05f, 0.05f, len), "MetalRust", q);
            int n = Mathf.RoundToInt(len / 0.28f);
            for (int i = 0; i <= n; i++) s.Box(a + d * (i / (float)n) + Vector3.up * 0.52f, new Vector3(i % 7 == 0 ? 0.06f : 0.025f, 1.04f, i % 7 == 0 ? 0.06f : 0.025f), "MetalRust", q);
        }

        static void Flight(Placed b, StairDef t)
        {
            float rise = b.height + 0.4f, run = 6f;
            var c = CellPos(b, t.x, t.z); float z0 = c.z - 1.5f, y0 = b.origin.y;
            bool solid = !b.plan.holes.Contains(t.x + t.z * 100);
            var s = new Shell();
            const int n = 21;
            for (int i = 0; i < n; i++)
            {
                float top = y0 + rise * (i + 1f) / n, z = z0 + run * (i + 0.5f) / n, h = solid ? top - y0 : Mathf.Min(top - y0 + 0.02f, 0.42f);
                s.Box(new Vector3(c.x, top - h * 0.5f, z), new Vector3(2.8f, h, run / n), "Concrete");
                s.Box(new Vector3(c.x, top + 0.005f, z - run / n * 0.42f), new Vector3(2.8f, 0.02f, 0.06f), "MetalRust");
            }
            float side = Mathf.Sign(t.walk - t.x) * 1.36f;
            for (int i = 1; i < n; i += 2) s.Box(new Vector3(c.x + side, y0 + rise * (i + 1f) / n + 0.48f, z0 + run * (i + 0.5f) / n), new Vector3(0.025f, 0.96f, 0.025f), "MetalRust");
            var ra = new Vector3(c.x + side, y0 + 1.02f, z0); var rb = new Vector3(c.x + side, y0 + rise + 1.02f, z0 + run);
            s.Box((ra + rb) * 0.5f, new Vector3(0.07f, 0.07f, (rb - ra).magnitude), "Wood", Quaternion.LookRotation(rb - ra));
            MeshObject(s, b.name + "_Flight" + t.x, b.root, false);
            var trim = new Shell();
            trim.Box(new Vector3(c.x - Mathf.Sign(t.walk - t.x) * 1.38f, y0 + b.height + 0.2f, z0 + run * 0.5f), new Vector3(0.05f, 0.5f, run + 0.1f), "Concrete");
            MeshObject(trim, b.name + "_Trim" + t.x, b.root, false);
            // Идти удобнее по гладкому пандусу, ступени только видимые
            var ramp = new GameObject("Ramp");
            ramp.transform.SetParent(b.root, false);
            ramp.transform.SetPositionAndRotation(new Vector3(c.x, y0 + rise * 0.5f, z0 + run * 0.5f), Quaternion.Euler(-Mathf.Atan2(rise, run) * Mathf.Rad2Deg, 0f, 0f));
            var bc = ramp.AddComponent<BoxCollider>();
            float len = Mathf.Sqrt(rise * rise + run * run);
            bc.size = new Vector3(2.9f, 0.3f, len + 0.10f); bc.center = new Vector3(0f, -0.15f, 0f);
            // боковая стенка, чтобы не упасть с марша
            var wall = new GameObject("RampSide");
            wall.transform.SetParent(ramp.transform, false);
            var wc = wall.AddComponent<BoxCollider>(); wc.size = new Vector3(0.08f, 1.0f, len); wc.center = new Vector3(side, 0.45f, 0f);
        }

        static void Wall(Shell s, Placed b, int x, int z, bool west, string outer)
        {
            var f = b.plan;
            int here = f.RoomAt(x, z), other = west ? f.RoomAt(x - 1, z) : f.RoomAt(x, z - 1);
            if (here < 0 && other < 0) return;
            var e = f.EdgeAt(x, z, west);
            if (e == Edge.Open) return;
            var mid = b.origin + new Vector3((x - f.W * 0.5f + (west ? 0f : 0.5f)) * Cell, 0f, (z - f.H * 0.5f + (west ? 0.5f : 0f)) * Cell);
            var normal = west ? Vector3.right : Vector3.forward;   // в сторону клетки here
            var along = west ? Vector3.forward : Vector3.right;
            float H = b.height;

            void Piece(float u0, float u1, float y0, float y1)
            {
                if (u0 <= -1.49f) u0 = -1.6f;
                if (u1 >= 1.49f) u1 = 1.6f;
                for (int k = 0; k < 2; k++)
                {
                    int r = k == 0 ? here : other;
                    var side = k == 0 ? normal : -normal;
                    if (r < 0)
                    {
                        float a = u0 <= -1.6f ? u0 - 0.1f : u0, c = u1 >= 1.6f ? u1 + 0.1f : u1;
                        Slab(a, c, y0 <= 0f ? -0.7f : y0, y1 >= H ? H + 0.2f : y1, side, 0.2f, outer);
                    }
                    else
                    {
                        var room = f.rooms[r];
                        const float split = 1.4f;
                        if (y0 < split) Slab(u0, u1, y0, Mathf.Min(y1, split), side, 0.1f, room.low);
                        if (y1 > split) Slab(u0, u1, Mathf.Max(y0, split), y1, side, 0.1f, room.high);
                    }
                }
            }
            void Slab(float u0, float u1, float y0, float y1, Vector3 side, float th, string mat)
            {
                var c = mid + along * ((u0 + u1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f) + side * (th * 0.5f);
                var size = Vector3.up * (y1 - y0) + new Vector3(Mathf.Abs(along.x), 0f, Mathf.Abs(along.z)) * (u1 - u0) + new Vector3(Mathf.Abs(side.x), 0f, Mathf.Abs(side.z)) * th;
                s.Box(c, size, mat);
            }
            void Hole(float half, float y0, float y1)
            {
                Piece(-1.5f, -half, 0f, H); Piece(half, 1.5f, 0f, H);
                Piece(-half, half, y1, H);
                if (y0 > 0f) Piece(-half, half, 0f, y0);
            }

            if (e == Edge.Wall) Piece(-1.5f, 1.5f, 0f, H);
            else if (e == Edge.Gap) Hole(0.95f, 0f, 2.45f);
            else if (e == Edge.Window)
            {
                Hole(0.64f, 1.0f, 2.32f);
                if (!f.bars) return;
                var bars = Spawn("Bars", b.root);
                bars.transform.position = mid + Vector3.up * 1.0f;
                bars.transform.rotation = Quaternion.LookRotation(here < 0 ? normal : -normal);
                Static(bars);
                Box(bars);
            }
            else
            {
                Hole(0.58f, 0f, 2.2f);
                var def = f.DoorAt(x, z, west);
                string frame = def.metal ? "MetalRust" : "Wood";
                var depth = new Vector3(Mathf.Abs(normal.x), 0f, Mathf.Abs(normal.z)) * 0.27f;
                var wide = new Vector3(Mathf.Abs(along.x), 0f, Mathf.Abs(along.z));
                foreach (int k in new[] { -1, 1 }) s.Box(mid + along * (k * 0.61f) + Vector3.up * 1.12f, depth + wide * 0.08f + Vector3.up * 2.24f, frame);
                s.Box(mid + Vector3.up * 2.22f, depth + wide * 1.3f + Vector3.up * 0.08f, frame);
                MakeDoor(b.root, mid, Quaternion.LookRotation(normal), def);
            }
        }

        static Door MakeDoor(Transform parent, Vector3 pos, Quaternion rot, DoorDef def)
        {
            var go = new GameObject("Door_" + def.uid);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var leaf = Spawn(def.metal ? "DoorMetal" : "DoorWood", go.transform);
            leaf.name = "Leaf";
            float side = LocalBounds(leaf).center.x >= 0f ? 1f : -1f;
            leaf.transform.localPosition = new Vector3(-side * 0.55f, 0.01f, 0f);
            Box(leaf);
            var d = go.AddComponent<Door>();
            d.uid = def.uid; d.leaf = leaf.transform; d.key = def.key; d.needsPower = def.power; d.metal = def.metal;
            d.lockedLine = def.line; d.unlockLine = def.unlock;
            var o = go.AddComponent<NavMeshObstacle>();
            o.shape = NavMeshObstacleShape.Box; o.center = Vector3.up * 1.1f; o.size = new Vector3(1.3f, 2.2f, 0.5f); o.carving = true; o.enabled = !string.IsNullOrEmpty(def.key) || def.power;
            Layer(go, Dyn);
            return d;
        }

        static void PlaceProp(Placed b, PropDef p)
        {
            if (p.side == 'X') return;
            var c = CellPos(b, p.x, p.z);
            Vector3 wall = p.side == 'N' ? Vector3.forward : p.side == 'S' ? Vector3.back : p.side == 'E' ? Vector3.right : p.side == 'W' ? Vector3.left : Vector3.zero;
            Vector3 pos; Quaternion rot;
            if (wall == Vector3.zero)
            {
                pos = c + new Vector3(p.off, p.side == 'T' ? b.height : p.y, p.inset);
                rot = Quaternion.Euler(0f, p.yaw, 0f);
            }
            else
            {
                var along = wall.x != 0f ? Vector3.forward : Vector3.right;
                pos = c + wall * (1.5f - 0.115f - p.inset) + along * p.off + Vector3.up * p.y;
                rot = Quaternion.LookRotation(-wall) * Quaternion.Euler(0f, p.yaw, 0f);
            }
            if (p.name[0] == '#')
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                string dn = p.name.Substring(1);
                q.name = dn; q.transform.SetParent(b.root, false);
                q.transform.SetPositionAndRotation(c + new Vector3(p.off, 0.006f + (decals++ % 5) * 0.0015f, p.inset), Quaternion.Euler(90f, p.yaw, 0f));
                q.transform.localScale = dn == "BloodDrag" ? new Vector3(1.7f, 3.4f, 1f) : dn == "Papers" ? new Vector3(1.9f, 1.9f, 1f) : Vector3.one * (1.7f + (float)rnd.NextDouble() * 0.9f);
                q.GetComponent<Renderer>().sharedMaterial = M(dn);
                q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return;
            }
            if (p.name[0] == '@')
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = p.name.Substring(1);
                q.transform.SetParent(b.root, false);
                q.transform.SetPositionAndRotation(pos + Vector3.up * 1.62f, Quaternion.LookRotation(wall));
                q.transform.localScale = p.name.StartsWith("@Writing") ? new Vector3(2.5f, 1.25f, 1f) : p.name == "@Hands" ? new Vector3(1.25f, 1.25f, 1f) : new Vector3(1.9f, 1.9f, 1f);
                if (!p.name.StartsWith("@Writing")) q.transform.position += Vector3.down * 0.25f;
                q.GetComponent<Renderer>().sharedMaterial = M(p.name.Substring(1));
                q.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return;
            }
            var g = Spawn(p.name, b.root);
            g.transform.SetPositionAndRotation(pos, rot);
            if (p.name == "OpLamp")
            {
                MakeLight(g, new Vector3(0f, -0.98f, 0f), new Color(0.85f, 0.95f, 1f), 9f, 7f, true, b.name.StartsWith("Sector_B") || b.name.StartsWith("Sector_C"));
                return;
            }
            if (p.name == "Candle")
            {
                var fl = MakeLight(g, new Vector3(0f, 0.30f, 0f), new Color(1f, 0.55f, 0.20f), 1.5f, 5f, false, false); fl.candle = true; fl.cullDistance = 22f;
                return;
            }
            if (p.name == "DeskLamp") MakeLight(g, new Vector3(0f, 0.24f, 0.12f), new Color(1f, 0.80f, 0.45f), 2.6f, 5.5f, false, false).cullDistance = 25f;
            if (p.name == "Pipes" || p.name == "Rubble" || p.name == "Curtain" || p.name == "Clock" || p.name == "Board" || p.name == "Doll" || p.name == "Phone") { Static(g); return; }
            if (p.name != "Cross") { var bc = Box(g); if (p.name == "Bed") bc.size = new Vector3(bc.size.x, 0.62f, bc.size.z); if (p.name == "Bed") bc.center = new Vector3(bc.center.x, 0.31f, bc.center.z); }
            if (p.name == "Wardrobe") MakeHide(g);
            else Static(g);
        }

        static int hideCount, decals;

        /// <summary>Мусор у стен и по углам: бумаги, осыпавшаяся штукатурка, паутина под потолком.</summary>
        static void Clutter(Placed b)
        {
            var f = b.plan;
            foreach (var r in f.rooms)
                foreach (var q in r.rects)
                {
                    if (r.id.StartsWith("stairs") || r.id == "ramp") continue;
                    int n = Mathf.Clamp(q[2] * q[3] / 3, 1, 6);
                    for (int i = 0; i < n; i++)
                    {
                        int x = q[0] + rnd.Next(q[2]), z = q[1] + rnd.Next(q[3]);
                        if (f.holes.Contains(x + z * 100)) continue;
                        float dx = (float)rnd.NextDouble() * 2f - 1f, dz = (float)rnd.NextDouble() * 2f - 1f; double k = rnd.NextDouble();
                        if (k < 0.45) PlaceProp(b, new PropDef { name = "#Papers", x = x, z = z, side = 'C', off = dx, inset = dz, yaw = (float)rnd.NextDouble() * 360f });
                        else if (k < 0.62) PlaceProp(b, new PropDef { name = "#Blood1", x = x, z = z, side = 'C', off = dx, inset = dz, yaw = (float)rnd.NextDouble() * 360f });
                        else
                        {
                            var g = Spawn("Rubble", b.root); g.transform.SetPositionAndRotation(CellPos(b, x, z) + new Vector3(dx * 1.1f, -0.02f, dz * 1.1f), Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f)); g.transform.localScale = Vector3.one * (0.35f + (float)rnd.NextDouble() * 0.4f); Static(g);
                        }
                    }
                    // паутина в двух углах
                    foreach (int k in new[] { 0, 1 })
                    {
                        int x = k == 0 ? q[0] : q[0] + q[2] - 1, z = k == 0 ? q[1] : q[1] + q[3] - 1; float s = k == 0 ? -1f : 1f;
                        var g = GameObject.CreatePrimitive(PrimitiveType.Quad); UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
                        g.name = "Cobweb"; g.transform.SetParent(b.root, false);
                        float w = 0.75f + (float)rnd.NextDouble() * 0.5f;
                        var corner = CellPos(b, x, z) + new Vector3(s * 1.38f, b.height - 0.01f, s * 1.38f);
                        var along = new Vector3(-s, 0f, -s).normalized;     // от угла внутрь комнаты
                        var rot = Quaternion.LookRotation(Vector3.Cross(Vector3.up, along), Vector3.up);
                        g.transform.SetPositionAndRotation(corner + along * w * 0.5f + Vector3.down * w * 0.5f, rot);
                        g.transform.localScale = new Vector3((Vector3.Dot(rot * Vector3.right, along) > 0f ? 1f : -1f) * w, w, 1f);
                        var rr = g.GetComponent<Renderer>(); rr.sharedMaterial = M("Cobweb"); rr.shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
        }

        static void MakeHide(GameObject g)
        {
            var h = g.AddComponent<HideSpot>();
            h.uid = "hide" + hideCount++;
            h.view = new GameObject("View").transform; h.view.SetParent(g.transform, false); h.view.localPosition = new Vector3(0.0f, 1.45f, 0.40f);
            h.exit = new GameObject("Exit").transform; h.exit.SetParent(g.transform, false); h.exit.localPosition = new Vector3(0f, 0.05f, 1.15f);
        }

        static void PlaceItem(Placed b, ItemDef i)
        {
            var pos = CellPos(b, i.x, i.z) + new Vector3(i.dx, i.y, i.dz);
            if (i.kind == "generator")
            {
                var gen = b.root.Cast<Transform>().First(t => t.name == "Generator").gameObject;
                var gi = gen.AddComponent<GeneratorItem>();
                gi.uid = i.uid;
                gi.lamp = MakeLight(gen, new Vector3(0f, 1.7f, 1.1f), new Color(1f, 0.55f, 0.25f), 6f, 8f, false, true).lamp;
                return;
            }
            MakeItem(b.root, i, pos);
        }

        static GameObject MakeItem(Transform parent, ItemDef i, Vector3 pos)
        {
            var g = Spawn(i.model, parent);
            g.name = "Item_" + i.uid;
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, i.yaw, 0f));
            Box(g, 0.16f);
            if (i.kind == "pickup")
            {
                var p = g.AddComponent<Pickup>();
                p.uid = i.uid; p.itemId = i.id; p.title = i.title; p.line = i.line;
            }
            else
            {
                var n = g.AddComponent<NoteItem>();
                n.uid = i.uid; n.itemId = i.id; n.title = i.title; n.body = i.text; n.flag = i.flag; n.document = i.document;
            }
            Layer(g, Dyn);
            return g;
        }

        static LampFlicker MakeLight(GameObject g, Vector3 local, Color c, float intensity, float range, bool flicker, bool power)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(g.transform, false);
            l.transform.localPosition = local;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            l.shadowStrength = 0.9f; l.shadowBias = 0.05f; l.shadowNearPlane = 0.25f;
            // Маленькие тени у ламп, чтобы все поместились в общий атлас
            var so = new SerializedObject(l.gameObject.AddComponent<UniversalAdditionalLightData>());
            var tier = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (tier != null) { tier.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); }
            var f = g.GetComponent<LampFlicker>();
            if (f == null) f = g.AddComponent<LampFlicker>();
            f.lamp = l; f.flicker = flicker; f.needsPower = power;
            return f;
        }

        static void PlaceLamps(Placed b, RoomDef r)
        {
            foreach (var q in r.rects)
            {
                bool cor = Mathf.Min(q[2], q[3]) == 1 && Mathf.Max(q[2], q[3]) > 3;
                int n = cor ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(q[2], q[3]) / 4f)) : 1;
                for (int k = 0; k < n; k++)
                {
                    float u = (k + 0.5f) / n;
                    float cx = q[0] + (q[2] >= q[3] && cor ? q[2] * u : q[2] * 0.5f), cz = q[1] + (q[3] > q[2] && cor ? q[3] * u : q[3] * 0.5f);
                    if (b.plan.holes.Count > 0 && r.id == "stairs") cz = q[1] + 0.6f;
                    if (r.id == "ramp") continue;
                    var pos = b.origin + new Vector3((cx - b.plan.W * 0.5f) * Cell, b.height, (cz - b.plan.H * 0.5f) * Cell);
                    var g = Spawn("Lamp", b.root);
                    g.transform.position = pos;
                    g.transform.rotation = Quaternion.Euler((float)rnd.NextDouble() * 5f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 5f);
                    if (r.lamp == 0) { foreach (var rr in g.GetComponentsInChildren<Renderer>()) rr.sharedMaterials = rr.sharedMaterials.Select(m => m == M("Bulb") ? M("Dark") : m).ToArray(); continue; }
                    bool big = q[2] * q[3] >= 9;
                    var c = r.lamp == 1 ? new Color(1f, 0.74f, 0.45f) : r.lamp == 3 ? new Color(0.78f, 0.92f, 0.72f) : new Color(1f, 0.82f, 0.58f);
                    var f = MakeLight(g, new Vector3(0f, -0.74f, 0f), c, big ? 9f : 6.5f, big ? 11f : 9f, r.lamp == 2 || (r.lamp == 3 && k % 2 == 1), r.lamp == 3);
                    f.bulb = null;
                }
            }
        }

        static EnemySpawn Foe(string prefab, EnemyKind kind, Vector3 pos, float yaw, int min, int max, params Vector3[] patrol)
        {
            var g = new GameObject("Spawn_" + kind);
            g.transform.SetParent(world, false);
            g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var e = g.AddComponent<EnemySpawn>();
            e.prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Prefabs/" + prefab + ".prefab");
            if (e.prefab == null) report.AppendLine("  нет персонажа " + prefab);
            e.kind = kind; e.stageMin = min; e.stageMax = max;
            e.patrol = patrol.Select((p, k) => { var t = new GameObject("P" + k).transform; t.SetParent(g.transform, false); t.position = p; return t; }).ToArray();
            return e;
        }

        static Vector3[] Cells(string b, params int[] xz)
        {
            var r = new Vector3[xz.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = CellPos(placed[b], xz[i * 2], xz[i * 2 + 1]) + Vector3.up * 0.05f;
            return r;
        }

        static EnemySpawn Quiet(string prefab, EnemyKind kind, Vector3 pos, float yaw, int max, params string[] lines)
        {
            var e = Foe(prefab, kind, pos, yaw, 0, max);
            e.passive = true; e.lines = lines;
            return e;
        }

        static void BuildPlaces()
        {
            placed.Clear(); hideCount = 0;
            const float up = 0.16f;
            Tower("Sector_A", new[] { Layouts.SectorA(), Layouts.SectorA2(), Layouts.SectorA3() }, new Vector3(0f, 11f + up, 0f), 3.3f, "Brick", true);
            Tower("Sector_B", new[] { Layouts.SectorB(), Layouts.SectorB2() }, new Vector3(-150f, 10f + up, 25f), 3.2f, "Brick", true);
            var c = new Vector3(10f, 25f + up, 165f);
            Tower("Sector_C", new[] { Layouts.SectorC(), Layouts.SectorC2() }, c, 3.5f, "Rock", false, 4.2f);
            Building("Sector_C_Basement", Layouts.SectorCBasement(), c + Vector3.down * 4f, 3.7f, "Concrete", false, false);
            var hs = new[] { new Vector3(-70f, 9f, -66f), new Vector3(-88f, 9.5f, -78f), new Vector3(-84f, 10f, -54f) };
            for (int i = 0; i < 3; i++) Building("House_" + i, Layouts.House(i), hs[i] + Vector3.up * up, 2.7f, "Wood", true, true);
            BuildStairs(c);
            BuildFlood(c);
            BuildPier();
            BuildShed();
            BuildLighthouse();
            BuildGraves();
            BuildFences();
            BuildEndingRoom();
            BuildOffice();
            BuildEnemies();
            BuildScares();
        }

        static void BuildStairs(Vector3 c)
        {
            var s = new Shell();
            float x = c.x + 1.5f, z0 = c.z, z1 = c.z + 6f, y0 = c.y, y1 = c.y - 4f;   // спуск на север, клетки (5,5) и (5,6)
            const int n = 20;
            for (int i = 0; i < n; i++)
            {
                float t = (i + 1f) / n, top = Mathf.Lerp(y0, y1, t);
                float z = Mathf.Lerp(z0, z1, (i + 0.5f) / n);
                s.Box(new Vector3(x, (top + y1) * 0.5f - 0.05f, z), new Vector3(2.8f, Mathf.Max(0.1f, top - y1 + 0.1f), 6f / n), "Concrete");
            }
            MeshObject(s, "Stairs", world, false);
            var ramp = new GameObject("StairsRamp");
            ramp.transform.SetParent(world, false);
            float len = Mathf.Sqrt(36f + 16f);
            ramp.transform.SetPositionAndRotation(new Vector3(x, (y0 + y1) * 0.5f - 0.02f, (z0 + z1) * 0.5f), Quaternion.Euler(Mathf.Atan2(4f, 6f) * Mathf.Rad2Deg, 0f, 0f));
            var bc = ramp.AddComponent<BoxCollider>();
            bc.size = new Vector3(2.9f, 0.3f, len + 0.25f); bc.center = new Vector3(0f, -0.15f, 0f);
            var rail = new Shell();
            foreach (int k in new[] { -1, 1 }) rail.Box(new Vector3(x + k * 1.5f, y0 + 0.5f, (z0 + z1) * 0.5f), new Vector3(0.12f, 1.0f, 6f), "MetalRust");
            rail.Box(new Vector3(x, y0 + 0.5f, z1 + 0.02f), new Vector3(3.1f, 1.0f, 0.12f), "MetalRust");
            MeshObject(rail, "StairsRail", world);
        }

        static void WaterPlane(string n, Vector3 pos, Vector2 size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Plane);
            q.name = n;
            UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(world, false);
            q.transform.position = pos;
            q.transform.localScale = new Vector3(size.x / 10f, 1f, size.y / 10f);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = M("FloodWater");
            r.shadowCastingMode = ShadowCastingMode.Off;
            var bc = q.AddComponent<BoxCollider>();
            bc.isTrigger = true; bc.size = new Vector3(10f, 0.02f, 10f);
            q.layer = 4;
        }

        static void BuildFlood(Vector3 c)
        {
            WaterPlane("FloodWater", new Vector3(c.x, c.y - 4f + 0.09f, c.z), new Vector2(24f, 24f));
            WaterPlane("SwampWater", new Vector3(-72f, 11.24f, 78f), new Vector2(27f, 27f));
        }

        static void LampPost(float x, float z, float yaw, bool lit, bool flicker = false)
        {
            var g = Spawn("LampPost", world);
            g.transform.SetPositionAndRotation(new Vector3(x, Ground(x, z) - 0.05f, z), Quaternion.Euler(0f, yaw, 0f));
            var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.12f; c.height = 4f; c.center = Vector3.up * 2f;
            if (!lit) { foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m == M("Bulb") ? M("Dark") : m).ToArray(); Static(g); return; }
            var f = MakeLight(g, new Vector3(0f, 3.75f, 0.78f), new Color(1f, 0.70f, 0.38f), 16f, 15f, flicker, false);
            f.cullDistance = 130f;
        }

        static ItemDef Def(string kind, string model, string uid, string id, string title, float yaw = 0f) => new ItemDef { kind = kind, model = model, uid = uid, id = id, title = title, yaw = yaw };

        static void BuildPier()
        {
            var s = new Shell();
            for (int i = 0; i < 88; i++)
            {
                float z = -205.6f - i * 0.5f;
                s.Box(new Vector3((float)rnd.NextDouble() * 0.12f, 1.82f + (float)rnd.NextDouble() * 0.03f, z), new Vector3(3.1f, 0.08f, 0.45f), "Wood");
            }
            for (int i = 0; i < 9; i++)
                foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(k * 1.45f, 0.4f, -207f - i * 5f), new Vector3(0.28f, 4.4f, 0.28f), "Wood");
            foreach (int k in new[] { -1, 1 }) s.Box(new Vector3(k * 1.45f, 1.7f, -227.5f), new Vector3(0.16f, 0.2f, 43f), "Wood");
            s.Box(new Vector3(0f, 1.55f, -204.6f), new Vector3(3.1f, 0.25f, 2.2f), "Wood", Quaternion.Euler(4f, 0f, 0f));
            MeshObject(s, "Pier", world);
            var tb = Spawn("Table", world);
            tb.transform.SetPositionAndRotation(new Vector3(3.6f, Ground(3.6f, -201f) - 0.02f, -201f), Quaternion.Euler(0f, 215f, 0f));
            Box(tb); Static(tb);
            var j = Spawn("Journal", world);
            j.name = "Journal";
            j.transform.SetPositionAndRotation(tb.transform.TransformPoint(new Vector3(0f, 0.78f, 0.4f)), Quaternion.Euler(0f, 215f, 0f));
            Box(j, 0.2f);
            var ji = j.AddComponent<JournalItem>(); ji.uid = "journal";
            Layer(j, Dyn);
            LampPost(5.4f, -199.6f, 215f, true);
            LampPost(-4.5f, -180f, 90f, true, true); LampPost(-7f, -141f, 90f, false); LampPost(-16f, -108f, 90f, true); LampPost(-4f, -66f, -90f, true, true); LampPost(5.5f, -28f, 250f, true);
            LampPost(-60f, -28f, 0f, true, true); LampPost(-112f, -19f, 0f, true); LampPost(-155.5f, 4.5f, 60f, true);
            LampPost(49f, 30f, -90f, true, true); LampPost(54f, 66f, -90f, false); LampPost(26f, 121f, 200f, true); LampPost(13f, 146.5f, 270f, true, true);
            LampPost(148f, -100f, 200f, true, true); LampPost(38f, -211f, 250f, true);
            foreach (var p in new[] { new Vector3(-3.2f, 0f, -201f), new Vector3(-4.0f, 0f, -202.4f) })
            { var cr = Spawn("Crate", world); cr.transform.SetPositionAndRotation(new Vector3(p.x, Ground(p.x, p.z), p.z), Quaternion.Euler(0f, p.z * 40f, 0f)); Box(cr); Static(cr); }
        }

        static void BuildShed()
        {
            const float cx = 34f, zN = -222f, zS = -240f, hw = 4.2f, fy = 1.32f, H = 3.4f;
            var s = new Shell();
            float midZ = (zN + zS) * 0.5f, len = zN - zS;
            s.Box(new Vector3(cx, fy - 0.1f, zN - 2.6f), new Vector3(hw * 2f, 0.2f, 5.2f), "Wood");
            foreach (int k in new[] { -1, 1 })
            {
                s.Box(new Vector3(cx + k * (hw - 0.65f), fy - 0.1f, midZ - 2.6f), new Vector3(1.3f, 0.2f, len - 5.2f), "Wood");
                s.Box(new Vector3(cx + k * hw, fy + H * 0.5f - 0.6f, midZ), new Vector3(0.14f, H + 1.2f, len), "Wood");
                for (int i = 0; i < 4; i++) s.Box(new Vector3(cx + k * (hw - 0.15f), 0f, zN - 1f - i * 5.3f), new Vector3(0.26f, 8.5f, 0.26f), "Wood");
                s.Box(new Vector3(cx + k * (hw * 0.5f + 0.29f), fy + H * 0.5f, zN), new Vector3(hw - 0.58f, H, 0.14f), "Wood");
                s.Box(new Vector3(cx + k * (hw * 0.5f + 0.2f), fy + H + 0.75f, midZ), new Vector3(hw + 1.0f, 0.14f, len + 1.2f), "Roof", Quaternion.Euler(0f, 0f, -k * 18f));
            }
            s.Box(new Vector3(cx, fy + 2.2f + (H - 2.2f) * 0.5f, zN), new Vector3(1.2f, H - 2.2f, 0.14f), "Wood");
            foreach (float z in new[] { zN, zS + 0.1f }) { s.Quad(new Vector3(cx - hw, fy + H, z), new Vector3(cx, fy + H + 1.4f, z), new Vector3(cx + hw, fy + H, z), new Vector3(cx + hw, fy + H, z), "Wood"); s.Quad(new Vector3(cx + hw, fy + H, z), new Vector3(cx, fy + H + 1.4f, z), new Vector3(cx - hw, fy + H, z), new Vector3(cx - hw, fy + H, z), "Wood"); }
            s.Box(new Vector3(cx, fy - 0.16f, zN + 0.9f), new Vector3(2.2f, 0.2f, 1.9f), "Wood", Quaternion.Euler(-5f, 0f, 0f));
            MeshObject(s, "BoatShed", world);
            MakeDoor(world, new Vector3(cx, fy, zN), Quaternion.identity, new DoorDef { uid = "shed", key = "shedKey", line = "Лодочный сарай. Заперт на ключ.", unlock = "Лодка! Она на месте." });
            var lamp = Spawn("Lamp", world); lamp.transform.position = new Vector3(cx, fy + H + 0.3f, zN - 3f);
            MakeLight(lamp, new Vector3(0f, -0.75f, 0f), new Color(1f, 0.72f, 0.42f), 9f, 11f, true, false);
            foreach (var p in new[] { new Vector3(cx - 3.4f, fy, zN - 1f), new Vector3(cx + 3.4f, fy, zN - 1.2f) }) { var b = Spawn("Barrel", world); b.transform.position = p; Box(b); Static(b); }
            var w = Spawn("Wardrobe", world); w.transform.SetPositionAndRotation(new Vector3(cx - hw + 0.12f, fy, zN - 3.4f), Quaternion.Euler(0f, 90f, 0f)); Box(w); MakeHide(w);

            var boat = Spawn("Boat", world);
            boat.transform.SetPositionAndRotation(new Vector3(cx, 0.32f, zN - 9.4f), Quaternion.Euler(0f, 180f, 0f));
            var bc = Box(boat); bc.size = new Vector3(bc.size.x, 0.9f, bc.size.z); bc.center = new Vector3(0f, 0.45f, bc.center.z);
            var bi = boat.AddComponent<BoatItem>(); bi.uid = "boat";
            bi.seat = new GameObject("Seat").transform; bi.seat.SetParent(boat.transform, false); bi.seat.localPosition = new Vector3(0f, 1.25f, -0.8f);
            Layer(boat, Dyn);
            var zone = new GameObject("IndoorZone_Shed").AddComponent<IndoorZone>();
            zone.transform.SetParent(world, false); zone.transform.position = new Vector3(cx, fy + 1.6f, midZ + 1f); zone.size = new Vector3(hw * 2f, 3.6f, len - 2f); zone.sector = "Shed";
        }

        static void BuildLighthouse()
        {
            float x = 198f, z = 11f, y = 17f;
            var s = new Shell();
            for (int i = 0; i < 6; i++) s.Tube(new Vector3(x, y - 0.6f + i * 3.6f, z), 3.5f - i * 0.2f, 3.3f - i * 0.2f, 3.6f, i % 2 == 0 ? "Plaster" : "Brick", 28, i == 5);
            s.Tube(new Vector3(x, y + 21f, z), 3.4f, 3.4f, 0.25f, "MetalRust", 28);
            s.Tube(new Vector3(x, y + 24.2f, z), 2.2f, 0.2f, 1.6f, "Roof", 20);
            for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4f; s.Box(new Vector3(x + Mathf.Cos(a) * 1.8f, y + 22.7f, z + Mathf.Sin(a) * 1.8f), new Vector3(0.12f, 3.1f, 0.12f), "MetalRust"); s.Box(new Vector3(x + Mathf.Cos(a) * 3.2f, y + 21.7f, z + Mathf.Sin(a) * 3.2f), new Vector3(0.08f, 1.0f, 0.08f), "MetalRust"); }
            MeshObject(s, "Lighthouse", world);
            var d = Spawn("DoorMetal", world); d.name = "LighthouseDoor"; d.transform.SetPositionAndRotation(new Vector3(x - 0.55f, y, z - 3.55f), Quaternion.identity); Static(d);
            var spin = new GameObject("Beam"); spin.transform.SetParent(world, false); spin.transform.position = new Vector3(x, y + 22.6f, z); spin.AddComponent<Spin>();
            var cone = new Shell(); cone.Tube(Vector3.zero, 0.5f, 15f, 150f, "Beam", 20, false);
            var cm = cone.Build("BeamCone", out _); Save(cm, "Mesh_Beam.asset");
            for (int k = 0; k < 2; k++)
            {
                var l = new GameObject("Spot").AddComponent<Light>();
                l.transform.SetParent(spin.transform, false); l.transform.localRotation = Quaternion.Euler(5f, k * 180f, 0f);
                l.type = LightType.Spot; l.spotAngle = 15f; l.innerSpotAngle = 8f; l.range = 330f; l.intensity = 2600f; l.color = new Color(0.86f, 0.92f, 1f); l.shadows = LightShadows.None;
                var v = new GameObject("Cone", typeof(MeshFilter), typeof(MeshRenderer));
                v.transform.SetParent(l.transform, false); v.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                v.GetComponent<MeshFilter>().sharedMesh = cm; v.GetComponent<MeshRenderer>().sharedMaterial = M("Beam"); v.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            var bed = Spawn("Crate", world); bed.transform.position = new Vector3(x - 3.4f, y, z - 4.2f); Box(bed); Static(bed);
            var n = Def("note", "Note", "l_note", "", "Записка смотрителя маяка", 30f);
            n.text = "Маяк горит только для катера. Как увидят с материка луч, значит, койка свободна.\n\nСегодня опять велели зажечь.";
            MakeItem(world, n, new Vector3(x - 3.5f, y + 0.76f, z - 4.3f));
            MakeItem(world, Def("pickup", "Battery", "l_bat", "battery", "Батарейки"), new Vector3(x - 3.15f, y + 0.76f, z - 4.1f));
            MakeItem(world, Def("pickup", "Medkit", "l_med", "medkit", "Аптечка"), new Vector3(x - 2.4f, y + 0.02f, z - 4.4f));
        }

        static void BuildGraves()
        {
            for (int i = 0; i < 18; i++)
            {
                float x = 71f + i % 6 * 3.6f + (float)rnd.NextDouble() * 0.7f, z = 91f + i / 6 * 4.6f + (float)rnd.NextDouble() * 0.7f;
                var c = Spawn("Cross", world);
                c.transform.SetPositionAndRotation(new Vector3(x, Ground(x, z) - 0.05f, z), Quaternion.Euler((float)rnd.NextDouble() * 12f - 6f, 180f + (float)rnd.NextDouble() * 20f - 10f, (float)rnd.NextDouble() * 14f - 7f));
                Box(c); Static(c);
            }
            var d = Def("note", "Folder", "g_doc", "", "Список с кладбища", 160f); d.document = true;
            d.text = "Под крестами нет имён, только номера.\n\n4, 9, 15, 22, 28, 31, 36, 40...\n\nПоследний крест свежий. Доска уже прибита, но земля под ней не тронута.\n\nНа доске вырезано: 67.";
            MakeItem(world, d, new Vector3(80.4f, Ground(80.4f, 93.4f) + 0.02f, 93.4f));
            LampPost(68.5f, 88f, 60f, true, true);
        }

        static void BuildFences()
        {
            void Line(float x0, float z0, float x1, float z1)
            {
                float len = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)); int n = Mathf.RoundToInt(len / 3f);
                for (int i = 0; i < n; i++)
                {
                    float t = (i + 0.5f) / n, x = Mathf.Lerp(x0, x1, t), z = Mathf.Lerp(z0, z1, t);
                    if (IslandShape.PathDistance(x, z, out _) < 3.6f || rnd.NextDouble() < 0.06) continue;
                    var f = Spawn("Fence", world);
                    f.transform.SetPositionAndRotation(new Vector3(x, Ground(x, z) - 0.12f, z), Quaternion.LookRotation(new Vector3(z0 - z1, 0f, x1 - x0)));
                    Box(f); Static(f);
                }
            }
            Line(-28f, -23f, 28f, -23f); Line(28f, -23f, 28f, 23f); Line(28f, 23f, -28f, 23f); Line(-28f, 23f, -28f, -23f);
            Line(66f, 85f, 95f, 85f); Line(95f, 85f, 95f, 107f); Line(95f, 107f, 66f, 107f); Line(66f, 107f, 66f, 85f);
        }

        static Transform endCam, endLook; static GameObject endRoom;

        static void BuildEndingRoom()
        {
            var f = new FloorPlan { W = 3, H = 3 };
            f.Room("end", 0, "TileFloor", "TileWall", "TileWall", new[] { 0, 0, 3, 3 }).windows = false;
            f.Prop("OpTable", 1, 1, 'C', 0f, -0.2f, 180f); f.Prop("Cabinet", 0, 2, 'N'); f.Prop("Table", 2, 1, 'E'); f.Prop("IVStand", 1, 1, 'C', -0.9f, 0.3f); f.Prop("Cabinet", 2, 2, 'N'); f.Prop("Sink", 0, 1, 'W');
            f.Prop("@Writing67", 1, 2, 'N', 0f, 0f, 0f, 0.35f);
            var b = Building("EndingRoom", f, new Vector3(0f, -90f, 0f), 3.1f, "Concrete", true, false);
            endRoom = b.root.gameObject;
            var lamp = Spawn("OpLamp", b.root); lamp.transform.position = b.origin + new Vector3(0f, 3.1f, 0.35f);
            var l = MakeLight(lamp, new Vector3(0f, -1.0f, 0f), new Color(0.86f, 0.95f, 1f), 7f, 8f, true, false); l.cullDistance = 500f;
            endCam = new GameObject("EndCamera").transform; endCam.SetParent(b.root, false); endCam.position = b.origin + new Vector3(0f, 1.12f, -0.75f); endCam.rotation = Quaternion.Euler(-48f, 0f, 0f);
            void Figure(string n, Vector3 p, float yaw)
            {
                var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Prefabs/" + n + ".prefab");
                if (pf == null) return;
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pf, b.root);
                g.transform.SetPositionAndRotation(b.origin + p, Quaternion.Euler(0f, yaw, 0f));
                if (n == "Nurse") { endLook = new GameObject("EndLook").transform; endLook.SetParent(b.root, false); endLook.position = b.origin + p + Vector3.up * 1.6f; }
            }
            Figure("Nurse", new Vector3(0.95f, 0f, 0.35f), 235f);
            Figure("Warden", new Vector3(-1.0f, 0f, 1.9f), 160f);
        }

        static Cutscene cut;

        /// <summary>Кабинет капитана для вступления и катер. Далеко под островом, игрок сюда не попадает.</summary>
        static void BuildOffice()
        {
            var f = new FloorPlan { W = 2, H = 2, bars = false };
            f.Room("office", 0, "Wood", "Wood", "Plaster", new[] { 0, 0, 2, 2 });
            var b = Building("Office", f, new Vector3(120f, -90f, 0f), 3.0f, "Brick", true, false);
            var r = b.root;
            void Put(string n, float x, float y, float z, float yaw, bool box = false) { var g = Spawn(n, r); g.transform.SetPositionAndRotation(b.origin + new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f)); }
            Put("Desk", 0f, 0f, 0.38f, 0f); Put("Phone", 0.58f, 0.78f, 0.82f, 160f); Put("DeskLamp", -0.55f, 0.78f, 0.88f, 20f); Put("Typewriter", 0.42f, 0.78f, 0.52f, 0f);
            Put("Chair", 0f, 0f, 2.15f, 0f); Put("Chair", -0.5f, 0f, -0.55f, 200f);
            Put("Board", 2.88f, 1.0f, -0.2f, 270f); Put("FileCab", 2.88f, 0f, 1.5f, 270f); Put("FileCab", 2.88f, 0f, 2.05f, 270f);
            Put("Bookcase", -2.88f, 0f, 1.9f, 90f); Put("Bookcase", -2.88f, 0f, 0.7f, 90f); Put("Clock", -0.9f, 2.25f, 2.89f, 180f); Put("Curtain", 1.5f, 0f, 2.88f, 180f); Put("Radiator", 1.5f, 0f, 2.88f, 180f);
            Put("Folder", -0.18f, 0.785f, 0.62f, 12f);
            var letter = Spawn("Note", r); letter.transform.SetPositionAndRotation(b.origin + new Vector3(0.05f, 0.788f, 0.66f), Quaternion.Euler(0f, 176f, 0f));
            var clock = new GameObject("ClockPoint").transform; clock.SetParent(r, false); clock.position = b.origin + new Vector3(-0.9f, 2.25f, 2.7f);
            Light L(string n, Vector3 p, Color col, float i, float range, LightType t, Vector3 look)
            {
                var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(r, false); l.transform.position = b.origin + p;
                l.type = t; l.color = col; l.intensity = i; l.range = range; l.shadows = LightShadows.Soft; l.shadowNearPlane = 0.1f;
                if (t == LightType.Spot) { l.spotAngle = 75f; l.innerSpotAngle = 30f; l.transform.rotation = Quaternion.LookRotation(look - p); }
                return l;
            }
            var lamp = L("LampLight", new Vector3(-0.55f, 1.04f, 0.80f), new Color(1f, 0.74f, 0.42f), 3.4f, 6f, LightType.Point, Vector3.zero);
            L("Key", new Vector3(-1.7f, 2.4f, -0.6f), new Color(1f, 0.80f, 0.56f), 9f, 7f, LightType.Spot, new Vector3(0.1f, 1.3f, 1.6f));
            L("Fill", new Vector3(0.9f, 1.5f, -1.2f), new Color(1f, 0.86f, 0.70f), 1.3f, 5f, LightType.Point, Vector3.zero).shadows = LightShadows.None;
            var win = L("WindowLight", new Vector3(1.5f, 1.9f, 3.4f), new Color(0.55f, 0.70f, 1f), 14f, 9f, LightType.Spot, new Vector3(0.2f, 0.9f, 0f));
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Prefabs/Chief.prefab");
            if (pf == null) { report.AppendLine("  нет персонажа Chief"); return; }
            var ch = (GameObject)PrefabUtility.InstantiatePrefab(pf, r);
            ch.transform.SetPositionAndRotation(b.origin + new Vector3(0f, 0f, 1.62f), Quaternion.Euler(0f, 180f, 0f));
            var boat = Spawn("Boat", world); boat.name = "CutBoat";
            var bl = Spawn("LampPost", boat.transform); UnityEngine.Object.DestroyImmediate(bl);
            var lan = new GameObject("Lantern").AddComponent<Light>(); lan.transform.SetParent(boat.transform, false); lan.transform.localPosition = new Vector3(0f, 1.1f, 0.9f); lan.type = LightType.Point; lan.color = new Color(1f, 0.62f, 0.28f); lan.intensity = 5f; lan.range = 9f;
            var can = Spawn("Candle", boat.transform); can.transform.localPosition = new Vector3(0.05f, 0.44f, 0.5f);
            var seat = new GameObject("Seat").transform; seat.SetParent(boat.transform, false); seat.localPosition = new Vector3(0f, 1.35f, -0.9f);
            cut = new GameObject("Cutscene").AddComponent<Cutscene>();
            cut.transform.SetParent(world, false);
            cut.office = r.gameObject; cut.officeOrigin = b.origin; cut.chief = ch.GetComponentInChildren<Animator>(); cut.letter = letter.transform; cut.clock = clock; cut.deskLamp = lamp; cut.windowLight = win;
            cut.boat = boat; cut.boatSeat = seat; cut.boatFrom = new Vector3(-16f, 0.1f, -345f); cut.boatTo = new Vector3(-5f, 0.1f, -262f);
        }

        static void BuildScares()
        {
            Scare Add(string b, int x, int z, ScareKind k, Vector3 size, int stage = 0, string line = "")
            {
                var g = new GameObject("Scare_" + k); g.transform.SetParent(world, false); g.transform.position = CellPos(placed[b], x, z) + Vector3.up * 1.2f;
                var s = g.AddComponent<Scare>(); s.kind = k; s.size = size; s.stageMin = stage; s.line = line;
                return s;
            }
            Transform Point(Scare s, Vector3 p) { var t = new GameObject("Point").transform; t.SetParent(s.transform, false); t.position = p; return t; }
            GameObject Pf(string n) => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/Prefabs/" + n + ".prefab");
            var a = Add("Sector_A", 6, 2, ScareKind.Runner, new Vector3(9f, 2.4f, 3f), 1); a.target = Point(a, Cells("Sector_A", 1, 4)[0]); a.move = new Vector3(30f, 0f, 0f); a.runner = Pf("Patient_Woman");
            Add("Sector_A_2", 6, 4, ScareKind.LampsOut, new Vector3(4f, 2.4f, 3f), 1, "Свет... Кто здесь?");
            Add("Sector_A_3", 7, 2, ScareKind.DoorSlam, new Vector3(8f, 2.4f, 5f), 1);
            var ph = Add("Sector_A_3", 11, 2, ScareKind.Phone, new Vector3(8f, 2.4f, 8f), 1, "Из трубки слышно только дыхание. А линия давно обрезана.");
            ph.target = placed["Sector_A_3"].root.Cast<Transform>().First(t => t.name == "Phone");
            var wc = Add("Sector_B", 5, 2, ScareKind.Wheelchair, new Vector3(8f, 2.4f, 3f), 2);
            var chair = Spawn("Wheelchair", placed["Sector_B"].root); chair.transform.SetPositionAndRotation(Cells("Sector_B", 9, 2)[0] + Vector3.back * 0.3f, Quaternion.Euler(0f, 90f, 0f)); wc.target = chair.transform; wc.move = new Vector3(-6.5f, 0f, 0f);
            Add("Sector_B_2", 5, 7, ScareKind.LampsOut, new Vector3(6f, 2.4f, 3f), 2, "Каблуки. Прямо за стеной.");
            var r2 = Add("Sector_C", 5, 3, ScareKind.Runner, new Vector3(4f, 2.4f, 3f), 3); r2.target = Point(r2, Cells("Sector_C", 0, 3)[0]); r2.move = new Vector3(27f, 0f, 0f); r2.runner = Pf("Patient_Whisperer");
            Add("Sector_C_Basement", 5, 7, ScareKind.LampsOut, new Vector3(4f, 2.4f, 4f), 3);
        }

        static void BuildEnemies()
        {
            // сектор A: на первом этаже слепой, на втором Женщина и Забинтованный, на третьем Долговязый
            Quiet("Patient_Whisperer", EnemyKind.Whisperer, Cells("Sector_A", 1, 1)[0], 200f, 3, "Ты вернулся в палату?", "Чай ещё тёплый. Значит, она рядом.", "Не подписывай. Ты ведь не подписал?");
            Foe("Patient_Blind", EnemyKind.Blind, Cells("Sector_A", 12, 4)[0], 270f, 1, 3, Cells("Sector_A", 1, 4, 6, 4, 11, 4, 6, 2, 10, 2, 7, 6));
            Quiet("Patient_Crawler", EnemyKind.Crawler, Cells("Sector_A_2", 3, 6)[0], 180f, 3, "Не закрывай дверь. В темноте он считает нас.", "Меня звали... Нет. Двадцать третий.", "Ключ у воды. Она холодная.");
            Foe("Patient_Woman", EnemyKind.Woman, Cells("Sector_A_2", 1, 2)[0], 20f, 1, 3, Cells("Sector_A_2", 1, 2, 5, 2, 6, 4, 2, 4, 10, 2));
            Foe("Patient_Bandaged", EnemyKind.Bandaged, Cells("Sector_A_2", 9, 6)[0], 180f, 1, 3, Cells("Sector_A_2", 9, 6, 10, 4, 6, 6, 8, 2, 1, 4));
            Foe("Patient_Tall", EnemyKind.Tall, Cells("Sector_A_3", 4, 6)[0], 180f, 1, 3, Cells("Sector_A_3", 4, 6, 5, 4, 1, 4, 11, 4, 7, 6, 3, 2, 9, 6));
            Quiet("Patient_Blind", EnemyKind.Blind, Cells("Sector_A_3", 9, 7)[0], 200f, 3, "Высокий ходит кругами. Иди, когда он свернёт.", "Главврач уехал. А голос в телефоне остался.");
            // сектор B
            var nurse = Cells("Sector_B", 1, 7, 5, 7, 10, 7, 11, 5, 10, 2, 5, 2, 0, 4, 6, 4, 2, 9, 6, 0).Concat(Cells("Sector_B_2", 1, 7, 6, 7, 10, 2, 5, 1, 2, 9)).ToArray();
            Foe("Nurse", EnemyKind.Nurse, Cells("Sector_B", 4, 8)[0] + Vector3.forward * 1.4f, 180f, 2, 3, nurse);
            Foe("Patient_Whisperer", EnemyKind.Whisperer, Cells("Sector_B", 8, 1)[0], 0f, 2, 3, Cells("Sector_B", 8, 1, 11, 2, 3, 2, 0, 3, 1, 1));
            Quiet("Patient_Blind", EnemyKind.Blind, Cells("Sector_B", 1, 0)[0], 20f, 3, "Каблуки... Слышишь? Не беги, она услышит.", "Койка 67 уже застелена.", "Она не бьёт. Один укол, и ты уже не ты.");
            Foe("Doctor", EnemyKind.Doctor, Cells("Sector_B_2", 4, 5)[0], 180f, 2, 3, Cells("Sector_B_2", 4, 5, 7, 5, 4, 2, 9, 2, 8, 7, 11, 4));
            Foe("Patient_Crawler", EnemyKind.Crawler, Cells("Sector_B_2", 10, 1)[0], 0f, 2, 3, Cells("Sector_B_2", 10, 1, 11, 3, 11, 7, 10, 8, 7, 8));
            Quiet("Patient_Woman", EnemyKind.Woman, Cells("Sector_B_2", 1, 1)[0], 40f, 3, "Тише. Доктор не любит, когда кричат.", "Он режет не тело. Он режет имена.");
            // лес
            Foe("Patient_Whisperer", EnemyKind.Whisperer, G(-70f, -32f), 0f, 2, 9, G(-50f, -30f), G(-85f, -5f), G(-105f, -25f), G(-60f, -50f));
            Foe("Patient_Bandaged", EnemyKind.Bandaged, G(48f, 52f), 180f, 2, 9, G(50f, 62f), G(66f, 82f), G(40f, 30f), G(38f, 100f));
            Foe("Patient_Whisperer", EnemyKind.Whisperer, G(-14f, -115f), 0f, 4, 9, G(-10f, -90f), G(-8f, -140f), G(10f, -120f));
            Foe("Patient_Blind", EnemyKind.Blind, G(-75f, 82f), 90f, 2, 9, G(-60f, 86f), G(-95f, 75f), G(-40f, 102f));
            Foe("Patient_Woman", EnemyKind.Woman, G(86f, 96f), 200f, 1, 9, G(75f, 90f), G(90f, 104f), G(62f, 92f));
            Foe("Patient_Tall", EnemyKind.Tall, G(120f, -60f), 0f, 1, 9, G(100f, -50f), G(140f, -85f), G(110f, -30f));
            // сектор C
            Foe("Warden", EnemyKind.Warden, Cells("Sector_C_Basement", 8, 7)[0], 200f, 3, 3, Cells("Sector_C_Basement", 2, 7, 6, 8, 8, 5, 5, 3, 1, 5, 3, 3).Concat(Cells("Sector_C", 5, 3, 1, 6)).ToArray());
            Foe("Patient_Blind", EnemyKind.Blind, Cells("Sector_C", 2, 6)[0], 180f, 3, 3, Cells("Sector_C", 1, 3, 2, 8, 8, 3, 4, 1, 5, 9));
            Foe("Patient_Tall", EnemyKind.Tall, Cells("Sector_C_2", 2, 7)[0], 90f, 3, 3, Cells("Sector_C_2", 2, 7, 5, 8, 8, 8, 2, 3, 8, 3));
            Foe("Patient_Crawler", EnemyKind.Crawler, Cells("Sector_C_2", 2, 1)[0], 0f, 3, 3, Cells("Sector_C_2", 2, 1, 7, 1, 4, 3));
            Quiet("Patient_Bandaged", EnemyKind.Bandaged, Cells("Sector_C_Basement", 4, 5)[0], 250f, 3, "Шестьдесят шесть было. Теперь полный комплект.", "Свети ему в глаза. Он ненавидит свет.", "Я тоже приехал искать пациента.");
            var hunter = Foe("Warden", EnemyKind.Warden, Cells("Sector_C_Basement", 7, 2)[0], 0f, 4, 9); hunter.hunting = true;
            // у лодки
            foreach (var p in new[] { G(14f, -192f), G(58f, -186f) }) { var e = Foe("Patient_Whisperer", EnemyKind.Whisperer, p, 0f, 4, 9); e.onBoat = true; e.hunting = true; }
        }

        static Vector3 G(float x, float z) => new Vector3(x, Ground(x, z) + 0.05f, z);

        // ================= природа =================
        static void BuildNature()
        {
            var forest = new GameObject("Forest").transform; forest.SetParent(world, false);
            int trees = 0, rocks = 0;
            string[] kinds = { "TreeA", "TreeB", "TreeC", "TreeD", "TreeA", "TreeB", "DeadTreeA", "DeadTreeB", "BirchA", "BirchB" };
            for (int i = 0; i < 12000 && trees < 620; i++)
            {
                float x = (float)rnd.NextDouble() * 480f - 240f, z = (float)rnd.NextDouble() * 480f - 240f;
                float path = IslandShape.PathDistance(x, z, out _);
                if (x > -14f && x < 22f && z > -52f && z < -20f) continue;   // вид на корпус из главного меню
                if (path < 4.4f || IslandShape.PadDistance(x, z) < 7f || IslandShape.Coast(x, z) < 9f) continue;
                float y = Ground(x, z);
                if (y < 3.2f || Steep(x, z) > 27f) continue;
                if (IslandShape.Fbm(x * 0.022f + 40f, z * 0.022f, 2) < -0.12f + (float)rnd.NextDouble() * 0.2f - (path < 25f ? 0.25f : 0f)) continue;
                bool swamp = Mathf.Abs(x + 72f) < 32f && Mathf.Abs(z - 78f) < 32f;
                string k = swamp ? (rnd.NextDouble() < 0.7 ? "DeadTreeA" : "DeadTreeB") : IslandShape.Fbm(x * 0.03f - 9f, z * 0.03f + 5f, 2) > 0.22f && rnd.NextDouble() < 0.6 ? kinds[8 + rnd.Next(2)] : kinds[rnd.Next(8)];
                var t = Tree(k, forest);
                float s = 0.82f + (float)rnd.NextDouble() * 0.45f;
                t.transform.SetPositionAndRotation(new Vector3(x, y - 0.06f, z), Quaternion.Euler((float)rnd.NextDouble() * 4f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 4f));
                t.transform.localScale = Vector3.one * s;
                var c = t.AddComponent<CapsuleCollider>(); c.radius = 0.32f; c.height = 6f; c.center = Vector3.up * 2.6f;
                trees++;
            }
            for (int i = 0, n = 0; i < 4000 && n < 70; i++)
            {
                float x = (float)rnd.NextDouble() * 440f - 220f, z = (float)rnd.NextDouble() * 440f - 220f, path = IslandShape.PathDistance(x, z, out _);
                if (path < 3.6f || path > 30f || IslandShape.PadDistance(x, z) < 4f || Ground(x, z) < 3.2f || Steep(x, z) > 20f) continue;
                var g = Spawn(n % 3 == 0 ? "Log" : "Stump", forest);
                g.transform.SetPositionAndRotation(new Vector3(x, Ground(x, z) - 0.04f, z), Quaternion.Euler(0f, (float)rnd.NextDouble() * 360f, 0f));
                Box(g); Static(g); n++;
            }
            for (int i = 0; i < 9000 && rocks < 230; i++)
            {
                float x = (float)rnd.NextDouble() * 520f - 260f, z = (float)rnd.NextDouble() * 520f - 260f, coast = IslandShape.Coast(x, z);
                bool shore = coast < 8f && coast > -14f;
                if (!shore && (coast < 0f || rnd.NextDouble() > 0.10)) continue;
                if (IslandShape.PathDistance(x, z, out _) < 4.5f || IslandShape.PadDistance(x, z) < 5f || (Mathf.Abs(x) < 6f && z < -190f) || (Mathf.Abs(x - 34f) < 9f && z < -200f)) continue;
                var r = Spawn("Rock" + (1 + rnd.Next(3)), forest);
                float s = shore ? 1.2f + (float)rnd.NextDouble() * 2.6f : 0.5f + (float)rnd.NextDouble() * 1.3f;
                r.transform.SetPositionAndRotation(new Vector3(x, Ground(x, z) + s * 0.1f, z), Quaternion.Euler((float)rnd.NextDouble() * 30f, (float)rnd.NextDouble() * 360f, (float)rnd.NextDouble() * 30f));
                r.transform.localScale = Vector3.one * s;
                var f = r.GetComponentInChildren<MeshFilter>();
                f.gameObject.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh;
                rocks++;
            }
            report.AppendLine("  деревьев " + trees + ", камней " + rocks);

            Plants("Grass", "GrassTuft", 15000, 1.5f, 26f, 0.42f, 0.55f, 0.62f, 2, 0f);
            Plants("Fern", "Fern", 2600, 2.4f, 30f, 0.55f, 0.45f, 0.42f, 6, 0.75f);
            Plants("Bush", "Bush", 900, 3.0f, 34f, 0.85f, 0.9f, 0.62f, 3, 0.12f);
        }

        /// <summary>Трава, папоротник и кусты: скрещённые карточки, собранные в сетки по 40 м.</summary>
        static void Plants(string name, string mat, int count, float near, float far, float h0, float dh, float ratio, int cards, float lean)
        {
            var chunks = new Dictionary<int, List<Vector3>>();
            int done = 0;
            for (int i = 0; i < count * 9 && done < count; i++)
            {
                float x = (float)rnd.NextDouble() * 470f - 235f, z = (float)rnd.NextDouble() * 470f - 235f;
                float path = IslandShape.PathDistance(x, z, out _);
                if (path < near + (float)rnd.NextDouble() * 1.2f || path > far || IslandShape.PadDistance(x, z) < 0.6f) continue;
                if (rnd.NextDouble() < path / (far + 8f)) continue;
                if (cards > 2 && IslandShape.Fbm(x * 0.06f + 3f, z * 0.06f, 2) < 0.02f) continue;
                float y = Ground(x, z);
                if (y < 2.6f || Steep(x, z) > 32f) continue;
                int key = Mathf.FloorToInt((x + 300f) / 40f) * 100 + Mathf.FloorToInt((z + 300f) / 40f);
                if (!chunks.TryGetValue(key, out var l)) chunks[key] = l = new List<Vector3>();
                l.Add(new Vector3(x, y, z)); done++;
            }
            var root = new GameObject(name + "Plants").transform; root.SetParent(world, false);
            foreach (var kv in chunks)
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                foreach (var p in kv.Value)
                {
                    float a = (float)rnd.NextDouble() * Mathf.PI * 2f, h = h0 + (float)rnd.NextDouble() * dh, w = h * ratio;
                    for (int k = 0; k < cards; k++, a += (lean > 0.5f ? Mathf.PI * 2f : Mathf.PI) / cards)
                    {
                        var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w; var side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                        var up = (Vector3.up + side * lean).normalized * h; int s = v.Count;
                        // два колена по высоте: лист гнётся на ветру и свисает
                        for (int r = 0; r < 3; r++)
                        {
                            float f = r * 0.5f; var c = p - Vector3.up * 0.05f + up * f + (side * lean * 0.35f - Vector3.up * lean * 0.45f) * h * f * f;
                            v.Add(c - d); v.Add(c + d); n.Add(Vector3.up); n.Add(Vector3.up); uv.Add(new Vector2(0f, f)); uv.Add(new Vector2(1f, f));
                        }
                        for (int r = 0; r < 2; r++) { int q = s + r * 2; t.AddRange(new[] { q, q + 3, q + 1, q, q + 2, q + 3 }); }
                    }
                }
                var m = new Mesh { name = name + kv.Key, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
                Save(m, name + "_" + kv.Key + ".asset");
                var g = new GameObject(m.name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root, false);
                g.GetComponent<MeshFilter>().sharedMesh = m;
                var rr = g.GetComponent<MeshRenderer>(); rr.sharedMaterial = M(mat); rr.shadowCastingMode = ShadowCastingMode.Off;
            }
            report.AppendLine("  " + name + ": " + done);
        }

        static GameObject Tree(string k, Transform parent)
        {
            var h = new GameObject(k); h.transform.SetParent(parent, false);
            var a = Spawn(k, h.transform); var b = Spawn(k + "_L1", h.transform);
            var ra = a.GetComponentsInChildren<Renderer>(); var rb = b.GetComponentsInChildren<Renderer>();
            var g = h.AddComponent<LODGroup>();
            g.SetLODs(new[] { new LOD(0.30f, ra), new LOD(0.025f, rb) });
            g.RecalculateBounds();
            return h;
        }

        static float Steep(float x, float z) => terrain.terrainData.GetSteepness((x + 300f) / 600f, (z + 300f) / 600f);

        // ================= системы =================
        static Game BuildSystems()
        {
            var sea = new GameObject("Sea", typeof(MeshFilter), typeof(MeshRenderer), typeof(Sea));
            sea.transform.SetParent(world, false);
            sea.GetComponent<MeshRenderer>().sharedMaterial = M("Water");
            sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional; moon.color = new Color(0.62f, 0.74f, 0.95f); moon.intensity = 5.2f;
            moon.shadows = LightShadows.Soft; moon.shadowStrength = 0.85f;
            moon.transform.rotation = Quaternion.Euler(42f, 35f, 0f);
            RenderSettings.sun = moon;
            RenderSettings.skybox = M("NightSky");
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.78f, 0.93f, 1.10f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.74f, 0.88f);
            RenderSettings.ambientGroundColor = new Color(0.34f, 0.41f, 0.49f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.0115f; RenderSettings.fogColor = new Color(0.300f, 0.345f, 0.390f);
            RenderSettings.reflectionIntensity = 0.25f;

            // объёмная обработка картинки
            var prof = Save(ScriptableObject.CreateInstance<VolumeProfile>(), "P67Volume.asset");
            T Add<T>() where T : VolumeComponent { var c = prof.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, prof); return c; }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>(); bloom.intensity.Override(0.45f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.72f);
            var vig = Add<Vignette>(); vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
            var ca = Add<ColorAdjustments>(); ca.postExposure.Override(0.3f); ca.contrast.Override(10f); ca.saturation.Override(-34f);
            var sm = Add<ShadowsMidtonesHighlights>(); sm.shadows.Override(new Vector4(0.93f, 1.0f, 1.04f, -0.02f)); sm.highlights.Override(new Vector4(1.04f, 1.0f, 0.94f, 0f));
            var fg = Add<FilmGrain>(); fg.type.Override(FilmGrainLookup.Medium2); fg.intensity.Override(0.32f); fg.response.Override(0.7f);
            Add<ChromaticAberration>().intensity.Override(0.08f);
            var wb = Add<WhiteBalance>(); wb.temperature.Override(-6f);
            EditorUtility.SetDirty(prof);
            var vol = new GameObject("Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = prof;

            // дождь
            var rainGo = new GameObject("Rain"); rainGo.transform.rotation = Quaternion.Euler(86f, 20f, 0f);
            var ps = rainGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main; main.startLifetime = 0.85f; main.startSpeed = 19f; main.startSize = 0.013f; main.maxParticles = 3000; main.simulationSpace = ParticleSystemSimulationSpace.World; main.loop = true; main.playOnAwake = true; main.startColor = Color.white;
            var em = ps.emission; em.rateOverTime = 2400f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(26f, 26f, 1f);
            var pr = rainGo.GetComponent<ParticleSystemRenderer>(); pr.renderMode = ParticleSystemRenderMode.Stretch; pr.velocityScale = 0.030f; pr.lengthScale = 1f; pr.sharedMaterial = M("Rain"); pr.shadowCastingMode = ShadowCastingMode.Off;

            // игрок
            var pl = new GameObject("Player"); pl.layer = 2; pl.tag = "Player";
            var cc = pl.AddComponent<CharacterController>(); cc.height = 1.78f; cc.radius = 0.28f; cc.center = Vector3.up * 0.89f; cc.stepOffset = 0.35f; cc.slopeLimit = 48f; cc.skinWidth = 0.03f;
            var camGo = new GameObject("Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(pl.transform, false); camGo.transform.localPosition = Vector3.up * 1.64f;
            var cam = camGo.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.Skybox; cam.backgroundColor = RenderSettings.fogColor; cam.fieldOfView = 66f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 420f;
            camGo.AddComponent<AudioListener>();
            var cd = cam.GetUniversalAdditionalCameraData(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var fl = new GameObject("Flashlight").AddComponent<Light>(); fl.transform.SetParent(camGo.transform, false); fl.transform.localPosition = new Vector3(0.24f, -0.22f, 0.62f);
            fl.type = LightType.Spot; fl.spotAngle = 62f; fl.innerSpotAngle = 22f; fl.range = 32f; fl.intensity = 480f; fl.color = new Color(1f, 0.93f, 0.80f); fl.shadows = LightShadows.Soft; fl.shadowNearPlane = 0.2f;
            var p = pl.AddComponent<Player>(); p.cam = cam; p.flashlight = fl; p.arms = BuildArms(camGo.transform);

            var we = new GameObject("Weather").AddComponent<Weather>(); we.moon = moon; we.rain = ps; we.volume = vol;

            var g = new GameObject("Game").AddComponent<Game>();
            g.player = p;
            g.intro = cut;
            Transform Point(string n, Vector3 pos, float yaw) { var t = new GameObject(n).transform; t.SetParent(g.transform, false); t.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f)); return t; }
            g.checkpoints = new[]
            {
                Point("Start_Pier", new Vector3(0f, 1.95f, -211f), 14f),
                Point("Start_SectorA", new Vector3(0.6f, Ground(0.6f, -200f) + 0.1f, -200f), 0f),
                Point("Start_SectorB", G(0f, -18f), 235f),
                Point("Start_SectorC", G(-151.5f, 4f), 90f),
                Point("Start_Escape", Cells("Sector_C_Basement", 2, 2)[0], 0f),
            };
            g.titleView = Point("TitleView", G(9f, -52f), -16f);
            g.endingRoom = endRoom; g.endingCamera = endCam; g.endingLookAt = endLook;
            pl.transform.SetPositionAndRotation(g.titleView.position, g.titleView.rotation);
            return g;
        }

        static Arms BuildArms(Transform cam)
        {
            string dir = "Assets/Characters/HeroArms/";
            var mat = Asset("HeroSkin", "Universal Render Pipeline/Lit");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "Textures/HeroArms_BaseColor.png"));
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "Textures/HeroArms_Normal.png")); mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_MetallicGlossMap", AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "Textures/HeroArms_MetallicSmoothness.png")); mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetFloat("_Smoothness", 1f);
            EditorUtility.SetDirty(mat); mats["HeroArms"] = mat;
            var root = new GameObject("Arms"); root.transform.SetParent(cam, false);
            var a = root.AddComponent<Arms>();
            var r = new GameObject("Right").transform; r.SetParent(root.transform, false);
            var l = new GameObject("Left").transform; l.SetParent(root.transform, false);
            Spawn("ArmR", r); Spawn("ArmL", l); var f = Spawn("ArmLight", r);
            foreach (var q in root.GetComponentsInChildren<Renderer>()) { q.shadowCastingMode = ShadowCastingMode.Off; q.lightProbeUsage = LightProbeUsage.Off; }
            a.right = r; a.left = l; a.flashlight = f;
            Layer(root, 2);
            return a;
        }

        static void BuildMapImage()
        {
            const int N = 768;
            var tex = new Texture2D(N, N, TextureFormat.RGB24, false);
            var px = new Color[N * N];
            var paper = new Color(0.74f, 0.68f, 0.53f); var ink = new Color(0.26f, 0.19f, 0.12f);
            for (int j = 0; j < N; j++)
                for (int i = 0; i < N; i++)
                {
                    float x = i / (N - 1f) * 600f - 300f, z = j / (N - 1f) * 600f - 300f;
                    float y = IslandShape.Height(x, z), nz = IslandShape.Fbm(x * 0.05f, z * 0.05f, 4);
                    var c = paper * (1f + nz * 0.10f);
                    if (y < 0f) { c = Color.Lerp(c, new Color(0.42f, 0.48f, 0.46f), 0.45f); if (Mathf.Repeat(z + Mathf.Sin(x * 0.12f) * 2f, 13f) < 0.9f && Mathf.Repeat(x + z, 38f) < 24f) c = Color.Lerp(c, ink, 0.28f); }
                    else
                    {
                        if (y < 0.55f) c = Color.Lerp(c, ink, 0.9f);
                        if (Mathf.Repeat(y, 3f) < 0.16f) c = Color.Lerp(c, ink, 0.22f);
                        if (IslandShape.PathDistance(x, z, out _) < 1.5f && Mathf.Repeat(x + z, 7f) < 4.4f) c = Color.Lerp(c, new Color(0.45f, 0.10f, 0.05f), 0.85f);
                    }
                    void Block(float cx, float cz, float hw, float hd) { float a = Mathf.Max(Mathf.Abs(x - cx) - hw, Mathf.Abs(z - cz) - hd); if (a < 0f) c = Color.Lerp(c, ink, a > -1.6f ? 0.95f : 0.45f); }
                    Block(0, 0, 19.5f, 13.5f); Block(-150, 25, 18, 15); Block(10, 165, 15, 15); Block(198, 11, 4, 4); Block(-70, -66, 4.5f, 4.5f); Block(-88, -78, 4.5f, 4.5f); Block(-84, -54, 4.5f, 4.5f); Block(34, -231, 4.2f, 9f); Block(0, -227, 1.6f, 22f);
                    px[j * N + i] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b));
                }
            tex.SetPixels(px);
            File.WriteAllBytes(Root + "/Resources/IslandMap.png", tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(Root + "/Resources/IslandMap.png");
        }

        // ================= навигация =================
        static void BuildNavigation(Game game)
        {
            Physics.SyncTransforms();
            endRoom.SetActive(false);
            if (cut != null) { cut.office.SetActive(false); cut.boat.SetActive(false); }
            var sources = new List<NavMeshBuildSource>();
            var bounds = new Bounds(new Vector3(0f, 15f, 0f), new Vector3(520f, 60f, 520f));
            UnityEngine.AI.NavMeshBuilder.CollectSources(bounds, 1 << 0, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
            endRoom.SetActive(true);
            var st = NavMesh.GetSettingsByID(0);
            st.agentRadius = 0.30f; st.agentHeight = 1.8f; st.agentSlope = 44f; st.agentClimb = 0.38f;
            st.overrideVoxelSize = true; st.voxelSize = 0.13f; st.minRegionArea = 3f;
            var data = UnityEngine.AI.NavMeshBuilder.BuildNavMeshData(st, sources, bounds, Vector3.zero, Quaternion.identity);
            Save(data, "IslandNavMesh.asset");
            var loader = new GameObject("NavMesh").AddComponent<NavLoader>();
            loader.data = data;
            report.AppendLine("  источников навигации " + sources.Count);
        }

        // ================= проверка =================
        static void Check()
        {
            NavMesh.RemoveAllNavMeshData();
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(Gen + "/IslandNavMesh.asset");
            var locks = UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsInactive.Include).Where(q => q.enabled).ToArray();
            foreach (var q in locks) q.enabled = false;
            var inst = NavMesh.AddNavMeshData(data);
            bool Reach(string name, Vector3 a, Vector3 b)
            {
                bool ok = NavMesh.SamplePosition(a, out var ha, 2.5f, -1) & NavMesh.SamplePosition(b, out var hb, 2.5f, -1);
                var path = new NavMeshPath();
                ok = ok && NavMesh.CalculatePath(ha.position, hb.position, -1, path) && path.status == NavMeshPathStatus.PathComplete;
                report.AppendLine((ok ? "  путь есть: " : "  НЕТ ПУТИ: ") + name + " " + b);
                return ok;
            }
            var start = G(0f, -200f);
            foreach (var i in UnityEngine.Object.FindObjectsByType<Interactable>(FindObjectsInactive.Include))
                if (!(i is Door) && !(i is HideSpot) && !(i is BoatItem)) Reach(i.uid, start, i.transform.position);
            Reach("лодочный сарай", start, new Vector3(34f, 1.4f, -225f));
            int hides = 0; foreach (var h in UnityEngine.Object.FindObjectsByType<HideSpot>(FindObjectsInactive.Include)) { var p = h.exit.position; if (!NavMesh.SamplePosition(p, out _, 0.8f, -1)) { report.AppendLine("  выход из шкафа закрыт: " + h.uid + " " + p); hides++; } }
            foreach (var e in UnityEngine.Object.FindObjectsByType<EnemySpawn>(FindObjectsInactive.Include)) if (!NavMesh.SamplePosition(e.transform.position, out _, 1.5f, -1)) report.AppendLine("  враг вне навигации: " + e.name + " " + e.transform.position);
            inst.Remove();
            foreach (var q in locks) q.enabled = true;
            Shots();
        }

        [MenuItem("Пациент 67/Снять проверочные кадры", priority = 20)]
        public static void Shots()
        {
            if (report == null) report = new StringBuilder();
            var game = UnityEngine.Object.FindAnyObjectByType<Game>();
            if (game == null) { Debug.LogWarning("Откройте сцену Assets/Game/Island.unity"); return; }
            Directory.CreateDirectory("Logs/P67Shots");
            var cam = game.player.cam; var fl = game.player.flashlight;
            var pos0 = cam.transform.position; var rot0 = cam.transform.rotation;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            Vector3 A(string b, int x, int z) => CellPos(placed[b], x, z) + Vector3.up * 1.6f;
            void Shot(string n, Vector3 from, Vector3 to, bool light)
            {
                cam.transform.position = from; cam.transform.rotation = Quaternion.LookRotation(to - from); fl.enabled = light;
                bool inside = IndoorZone.All.Any(q => q.Contains(from));
                float d = RenderSettings.fogDensity; var am = (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
                if (inside) { RenderSettings.ambientSkyColor *= 0.12f; RenderSettings.ambientEquatorColor *= 0.12f; RenderSettings.ambientGroundColor *= 0.12f; }
                var fc = RenderSettings.fogColor; if (inside) RenderSettings.fogColor = new Color(0.012f, 0.015f, 0.018f); cam.backgroundColor = RenderSettings.fogColor; cam.targetTexture = rt; cam.Render(); RenderSettings.fogColor = fc; cam.backgroundColor = fc; RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes("Logs/P67Shots/" + n + ".jpg", tex.EncodeToJPG(88));
                cam.targetTexture = null; RenderTexture.active = null;
                (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = am;
            }
            Shot("01_title", G(9f, -52f) + Vector3.up * 1.64f, G(-5f, 0f) + Vector3.up * 2.5f, false);
            Shot("02_pier", new Vector3(0f, 3.6f, -215f), new Vector3(3f, 3f, -200f), false);
            if (placed.Count > 0)
            {
                Shot("03_a_hall", A("Sector_A", 6, 0), A("Sector_A", 6, 4), true);
                Shot("04_a_corridor", A("Sector_A", 1, 4), A("Sector_A", 12, 4), false);
                Shot("05_a_ward", A("Sector_A", 1, 3), A("Sector_A", 0, 0), true);
                Shot("06_a_office", A("Sector_A", 10, 5), A("Sector_A", 12, 8) + Vector3.down, true);
                Shot("06b_a2_hydro", A("Sector_A_2", 9, 3), A("Sector_A_2", 12, 0) + Vector3.down, true);
                Shot("06c_a2_day", A("Sector_A_2", 8, 3), A("Sector_A_2", 5, 0) + Vector3.down * 0.5f, true);
                Shot("06d_a_stairs", A("Sector_A", 1, 5), A("Sector_A", 0, 7) + Vector3.up * 1f, true);
                Shot("06e_a3_attic", A("Sector_A_3", 3, 5), A("Sector_A_3", 4, 8) + Vector3.down, true);
                Shot("06f_a2_shock", A("Sector_A_2", 8, 6), A("Sector_A_2", 10, 8) + Vector3.down * 0.6f, true);
                Shot("08b_b2_exp", A("Sector_B_2", 5, 3), A("Sector_B_2", 3, 6) + Vector3.down * 0.5f, true);
                Shot("08c_b2_morgue", A("Sector_B_2", 7, 3), A("Sector_B_2", 7, 6) + Vector3.down, true);
                Shot("08d_b2_stairs", A("Sector_B_2", 2, 6), A("Sector_B_2", 1, 4) + Vector3.down * 2.5f, true);
                Shot("10b_c2_beds", A("Sector_C_2", 1, 4), A("Sector_C_2", 3, 9) + Vector3.down, true);
                Shot("07_b_front", G(-140f, -8f) + Vector3.up * 1.6f, G(-152f, 12f) + Vector3.up * 2f, false);
                Shot("08_b_corridor", A("Sector_B", 11, 2), A("Sector_B", 0, 2), true);
                Shot("09_b_gen", A("Sector_B", 10, 3), A("Sector_B", 8, 5) + Vector3.down * 0.5f, true);
                Shot("10_c_front", G(22f, 128f) + Vector3.up * 1.6f, G(8f, 150f) + Vector3.up * 3f, false);
                Shot("11_c_stairs", A("Sector_C", 5, 4), A("Sector_C", 5, 6) + Vector3.down * 3f, true);
                Shot("12_c_basement", A("Sector_C_Basement", 1, 7), A("Sector_C_Basement", 8, 8), true);
                Shot("13_c_ward67", A("Sector_C_Basement", 1, 2), A("Sector_C_Basement", 3, 1) + Vector3.down, true);
                Shot("14_ending", endCam.position, endLook.position, false);
            }
            if (cut != null)
            {
                cut.office.SetActive(true); cut.boat.SetActive(true); cam.fieldOfView = 50f; var o = cut.office.transform; var oc = placed["Office"].origin;
                Shot("20_office", oc + new Vector3(-2.3f, 1.75f, -2.4f), oc + new Vector3(0.2f, 1.2f, 1.3f), false);
                Shot("21_chief", oc + new Vector3(0.65f, 1.46f, -0.4f), oc + new Vector3(0f, 1.6f, 1.55f), false);
                cut.boat.transform.SetPositionAndRotation(new Vector3(-9f, 0.15f, -300f), Quaternion.Euler(0f, 7f, 0f));
                float fd = RenderSettings.fogDensity; RenderSettings.fogDensity = 0.0062f;
                Shot("22_boat", new Vector3(-6f, 2.4f, -308f), new Vector3(-6f, 5f, -260f), false); RenderSettings.fogDensity = fd;
                cut.office.SetActive(false); cut.boat.SetActive(false); cam.fieldOfView = 66f;
            }
            Shot("23_sea", new Vector3(3f, 3.6f, -238f), new Vector3(-30f, 1.5f, -262f), false);
            Shot("24_shore", G(-34f, -196f) + Vector3.up * 1.7f, new Vector3(-60f, 0f, -225f), false);
            Shot("25_tree", G(-11f, -120f) + Vector3.up * 1.6f, G(-20f, -108f) + Vector3.up * 4f, true);
            Shot("15_shed", new Vector3(34f, 2.9f, -223f), new Vector3(34f, 0.8f, -232f), true);
            Shot("16_lighthouse", G(168f, 2f) + Vector3.up * 1.6f, new Vector3(198f, 28f, 11f), false);
            Shot("17_graves", G(74f, 86.5f) + Vector3.up * 1.6f, G(82f, 98f) + Vector3.up * 0.6f, true);
            Shot("18_forest", G(-11f, -120f) + Vector3.up * 1.6f, G(-10f, -80f) + Vector3.up * 1.8f, true);
            Shot("19_above", new Vector3(-120f, 150f, -330f), new Vector3(0f, 5f, 0f), false);
            fl.enabled = false; cam.transform.SetPositionAndRotation(pos0, rot0);
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
