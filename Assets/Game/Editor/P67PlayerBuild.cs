using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Собирает игру в exe. Меню: Пациент 67 -> Собрать EXE для Windows.</summary>
    public static class P67PlayerBuild
    {
        const string Dir = "Build";
        const string Exe = Dir + "/Пациент 67.exe";

        [MenuItem("Пациент 67/Собрать EXE для Windows", priority = 1)]
        public static void Build()
        {
            Directory.CreateDirectory("Logs");
            void Log(string t) { File.WriteAllText("Logs/P67Exe.txt", t); Debug.Log("Пациент 67: " + t); }
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Log("ОТМЕНА: сначала остановите игру"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { Log("ОТМЕНА: сцена не сохранена"); return; }
            Log("СБОРКА");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // Только DirectX 11: шейдеры собираются вдвое быстрее
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            // Прошлые данные удаляем: прерванная сборка могла оставить в них испорченные файлы
            if (Directory.Exists(Dir + "/Пациент 67_Data")) Directory.Delete(Dir + "/Пациент 67_Data", true);
            Directory.CreateDirectory(Dir);
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { P67Builder.ScenePath },
                locationPathName = Exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.CleanBuildCache
            });
            string t = r.summary.result == BuildResult.Succeeded ? "ГОТОВО" : "ОШИБКА";
            t += " размер " + r.summary.totalSize / 1048576 + " МБ, время " + r.summary.totalTime + ", ошибок " + r.summary.totalErrors + "\n";
            foreach (var s in r.steps) foreach (var m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception) t += m.content + "\n";
            Log(t);
        }

        [MenuItem("Пациент 67/Проверить готовый EXE", priority = 22)]
        public static void Check()
        {
            string dir = Path.GetFullPath("Logs/P67Shots");
            Directory.CreateDirectory(dir);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.GetFullPath(Exe),
                "-p67check \"" + dir + "\" -logFile \"" + Path.GetFullPath("Logs/P67Player.log") + "\"") { UseShellExecute = false });
        }
    }
}
