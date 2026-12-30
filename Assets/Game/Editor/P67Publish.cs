using System.IO;
using UnityEditor;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Отправка проекта и сборки в репозиторий. Запускает gitea_push.bat в видимом окне.</summary>
    public static class P67Publish
    {
        [MenuItem("Пациент 67/Отправить в Gitea", priority = 40)]
        public static void Push() => Run("gitea_push.bat");

        [MenuItem("Пациент 67/Отправить на GitHub", priority = 41)]
        public static void PushGitHub() => Run("github_upload.bat");

        static void Run(string file)
        {
            string bat = Path.GetFullPath(file);
            if (!File.Exists(bat)) { Debug.LogError("Нет файла " + bat); return; }
            AssetDatabase.SaveAssets();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(bat) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(bat) });
        }
    }
}
