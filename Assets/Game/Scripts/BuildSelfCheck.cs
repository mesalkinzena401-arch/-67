using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace P67
{
    /// <summary>Проверка готового exe. Работает только при запуске с ключом -p67check папка, в обычной игре не участвует.</summary>
    public class BuildSelfCheck : MonoBehaviour
    {
        string dir;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor) return;
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-p67check");
            if (i < 0 || i + 1 >= a.Length) return;
            var go = new GameObject("BuildSelfCheck");
            DontDestroyOnLoad(go);
            go.AddComponent<BuildSelfCheck>().dir = a[i + 1];
        }

        IEnumerator Start()
        {
            // Сохранение игрока не трогаем: запоминаем и возвращаем
            string save = Path.Combine(Application.persistentDataPath, "patient67_save.json");
            string old = File.Exists(save) ? File.ReadAllText(save) : null;
            yield return new WaitForSecondsRealtime(5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "exe_1_menu.png"));
            yield return new WaitForSecondsRealtime(1f);
            Game.I.NewGame();
            yield return new WaitForSecondsRealtime(5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "exe_1b_cutscene.png"));
            yield return new WaitForSecondsRealtime(1f);
            Game.I.intro.Skip();
            yield return new WaitForSecondsRealtime(3f);
            int f0 = Time.frameCount; float t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(4f);
            string fps = ((Time.frameCount - f0) / (Time.realtimeSinceStartup - t0)).ToString("0");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "exe_2_pier.png"));
            yield return new WaitForSecondsRealtime(1f);
            Game.I.player.Teleport(new Vector3(0f, 11.4f, -11f), 0f);
            yield return new WaitForSecondsRealtime(2.5f);
            f0 = Time.frameCount; t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(4f);
            string fps2 = ((Time.frameCount - f0) / (Time.realtimeSinceStartup - t0)).ToString("0");
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "exe_3_hall.png"));
            yield return new WaitForSecondsRealtime(1f);
            File.WriteAllText(Path.Combine(dir, "exe_check.txt"),
                "Состояние: " + Game.I.State + "\nКадров в секунду, остров: " + fps + "\nКадров в секунду, здание: " + fps2 +
                "\nЭкран: " + Screen.width + "x" + Screen.height + "\nВидеокарта: " + SystemInfo.graphicsDeviceName + "\n");
            if (old != null) File.WriteAllText(save, old); else if (File.Exists(save)) File.Delete(save);
            Application.Quit();
        }
    }
}
