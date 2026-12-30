using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace P67
{
    [Serializable]
    public class SaveData
    {
        public int stage;
        public float health = 100f;
        public float battery = 100f;
        public List<string> items = new List<string>();
        public List<string> flags = new List<string>();
        public List<string> taken = new List<string>();

        static string FilePath => Path.Combine(Application.persistentDataPath, "patient67_save.json");
        public static bool Exists => File.Exists(FilePath);

        public void Write()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(this, true)); }
            catch (Exception e) { Debug.LogWarning("Не удалось сохранить игру: " + e.Message); }
        }

        public static SaveData Read()
        {
            try { return Exists ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : null; }
            catch (Exception e) { Debug.LogWarning("Не удалось загрузить игру: " + e.Message); return null; }
        }

        public SaveData Copy() => JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(this));
    }
}
