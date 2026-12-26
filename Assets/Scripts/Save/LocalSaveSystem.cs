using System;
using System.IO;
using MAMO.Core;
using UnityEngine;

namespace MAMO.Save
{
    /// <summary>
    /// Atomic local JSON persistence stored inside Application.persistentDataPath.
    /// Includes backup file fallback to protect player stats on Android devices.
    /// </summary>
    public static class LocalSaveSystem
    {
        private const string FileName = "mamo_chrono_save.json";
        private const string BackupFileName = "mamo_chrono_save.bak";

        private static SaveData _cached;

        public static string SaveFilePath => Path.Combine(Application.persistentDataPath, FileName);
        public static string BackupFilePath => Path.Combine(Application.persistentDataPath, BackupFileName);

        public static SaveData Current
        {
            get
            {
                if (_cached == null)
                {
                    _cached = Load();
                }
                return _cached;
            }
        }

        public static SaveData Load()
        {
            SaveData loaded = TryRead(SaveFilePath) ?? TryRead(BackupFilePath);
            if (loaded == null)
            {
                loaded = new SaveData();
            }

            loaded.Sanitize();
            _cached = loaded;
            return _cached;
        }

        public static bool Save(SaveData data = null)
        {
            SaveData target = data ?? Current;
            target.lastSavedUtc = DateTime.UtcNow.ToString("o");
            target.Sanitize();
            _cached = target;

            try
            {
                string path = SaveFilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(target, true);
                string tempPath = path + ".tmp";
                File.WriteAllText(tempPath, json);

                if (File.Exists(path))
                {
                    File.Copy(path, BackupFilePath, true);
                    File.Delete(path);
                }

                File.Move(tempPath, path);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LocalSaveSystem] Failed to save local data: " + ex.Message);
                return false;
            }
        }

        public static void ResetProgressKeepSettings()
        {
            SaveData s = Current;
            int preset = s.graphicsPreset;
            float vol = s.masterVolume;
            float sens = s.aimSensitivity;
            bool invert = s.invertY;
            int fps = s.targetFps;

            _cached = new SaveData
            {
                graphicsPreset = preset,
                masterVolume = vol,
                aimSensitivity = sens,
                invertY = invert,
                targetFps = fps
            };
            Save(_cached);
        }

        private static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[LocalSaveSystem] Could not read " + path + ": " + ex.Message);
                return null;
            }
        }
    }
}
