#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Настраивает импорт моделей и собирает префабы.
// Меню Unity: Пациент 67 -> Собрать префабы персонажей
public class Patient67CharacterSetup : AssetPostprocessor
{
    const string Root = "Assets/Characters";
    static readonly string[] Names = { "Patient_Whisperer", "Patient_Bandaged", "Patient_Blind", "Nurse", "Warden", "Patient_Crawler", "Patient_Tall", "Patient_Woman", "Doctor", "Chief" };

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root + "/")) return;
        var importer = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("_Normal.png")) importer.textureType = TextureImporterType.NormalMap;
        if (assetPath.EndsWith("_MetallicSmoothness.png")) importer.sRGBTexture = false;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Root + "/")) return;
        var importer = (ModelImporter)assetImporter;
        var clips = importer.defaultClipAnimations;
        foreach (var clip in clips)
        {
            clip.name = ShortName(clip.name);
            clip.loopTime = clip.name == "Idle" || clip.name == "Walk" || clip.name == "Run";
        }
        importer.clipAnimations = clips;
    }

    static string ShortName(string name)
    {
        int i = name.LastIndexOf('|');
        return i >= 0 ? name.Substring(i + 1) : name;
    }

    [MenuItem("Пациент 67/Собрать префабы персонажей")]
    public static void BuildPrefabs()
    {
        int done = 0;
        foreach (var n in Names)
            if (BuildOne(n)) done++;
        AssetDatabase.SaveAssets();
        Debug.Log("Пациент 67: готово префабов: " + done + " из " + Names.Length + ". Папка: " + Root + "/Prefabs");
    }

    static bool BuildOne(string n)
    {
        string dir = Root + "/" + n;
        string fbxPath = dir + "/" + n + ".fbx";
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        if (model == null) { Debug.LogError("Не найдена модель " + fbxPath); return false; }

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) { Debug.LogError("Не найден шейдер URP Lit"); return false; }

        // Материал
        string matPath = dir + "/" + n + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
        mat.SetTexture("_BaseMap", Tex(dir, n, "BaseColor"));
        mat.SetTexture("_BumpMap", Tex(dir, n, "Normal"));
        mat.SetTexture("_MetallicGlossMap", Tex(dir, n, "MetallicSmoothness"));
        mat.SetFloat("_Smoothness", 1f);
        mat.EnableKeyword("_NORMALMAP");
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(mat);

        // Аниматор: параметр Speed (м/с) и триггер Attack
        var clips = AssetDatabase.LoadAllAssetsAtPath(fbxPath).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        string attackName = n == "Nurse" ? "Inject" : "Attack";
        string ctrlPath = dir + "/" + n + ".controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle"); idle.motion = Clip(clips, "Idle");
        var walk = sm.AddState("Walk"); walk.motion = Clip(clips, "Walk");
        var run = sm.AddState("Run"); run.motion = Clip(clips, "Run");
        var attack = sm.AddState("Attack"); attack.motion = Clip(clips, attackName);
        sm.defaultState = idle;
        Link(idle, walk, AnimatorConditionMode.Greater, 0.1f);
        Link(walk, idle, AnimatorConditionMode.Less, 0.1f);
        Link(walk, run, AnimatorConditionMode.Greater, 1.6f);
        Link(run, walk, AnimatorConditionMode.Less, 1.6f);
        var any = sm.AddAnyStateTransition(attack);
        any.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        any.duration = 0.1f; any.hasExitTime = false; any.canTransitionToSelf = false;
        var back = attack.AddTransition(idle);
        back.hasExitTime = true; back.exitTime = 0.95f; back.duration = 0.1f;

        // Префаб
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
        go.name = n;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
        var animator = go.GetComponent<Animator>();
        if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = ctrl;
        animator.applyRootMotion = false;
        var col = go.AddComponent<CapsuleCollider>();
        float s = Mathf.Max(0.0001f, go.transform.localScale.y);
        col.height = 1.75f / s; col.radius = 0.3f / s; col.center = new Vector3(0f, 0.875f / s, 0f);

        if (!AssetDatabase.IsValidFolder(Root + "/Prefabs")) AssetDatabase.CreateFolder(Root, "Prefabs");
        PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/" + n + ".prefab");
        Object.DestroyImmediate(go);
        return true;
    }

    static Texture2D Tex(string dir, string n, string kind)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/Textures/" + n + "_" + kind + ".png");
        if (t == null) Debug.LogWarning("Нет текстуры " + n + "_" + kind);
        return t;
    }

    static AnimationClip Clip(AnimationClip[] clips, string name)
    {
        var c = clips.FirstOrDefault(x => ShortName(x.name) == name);
        if (c == null) Debug.LogWarning("Нет анимации " + name);
        return c;
    }

    static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float value)
    {
        var t = from.AddTransition(to);
        t.AddCondition(mode, value, "Speed");
        t.hasExitTime = false; t.duration = 0.2f;
    }
}
#endif
