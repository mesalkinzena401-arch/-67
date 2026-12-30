using System.IO;
using UnityEditor;
using UnityEngine;

namespace P67.EditorTools
{
    /// <summary>Отправка проекта и сборки в репозиторий. Запускает gitea_push.bat в видимом окне.</summary>
    public static class P67Publish
    {
        [MenuItem("Пациент 67/Отправить в Gitea", priority = 40)]
        public static void Push()
        {
            string bat = Path.GetFullPath("gitea_push.bat");
            if (!File.Exists(bat)) { Debug.LogError("Нет файла " + bat); return; }
            AssetDatabase.SaveAssets();
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(bat) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(bat) });
        }
    }
}
