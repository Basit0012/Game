using System;
using System.IO;
using UnityEngine;

namespace EndlessHallway.Progression
{
    /// <summary>
    /// Versioned JSON persistence for the main checkpoint. Writes go through a temp file and
    /// File.Replace, keeping the previous good save as .bak. If the main file is damaged the
    /// backup is tried before giving up, so one bad write never costs the player their run.
    /// Same pattern as FinaleSaveSystem, which keeps owning the ending record.
    /// </summary>
    public sealed class SaveService
    {
        public const int CurrentVersion = 1;
        public const string DefaultFileName = "endless_hallway_save.json";

        private readonly string _filePath;

        public string FilePath => _filePath;
        public string BackupPath => _filePath + ".bak";
        public bool LastLoadWasCorrupt { get; private set; }
        public bool LastLoadUsedBackup { get; private set; }

        public SaveService(string filePath = null)
        {
            _filePath = string.IsNullOrWhiteSpace(filePath)
                ? Path.Combine(Application.persistentDataPath, DefaultFileName)
                : filePath;
        }

        public bool Exists()
        {
            return File.Exists(_filePath) || File.Exists(BackupPath);
        }

        /// <summary>Returns the saved checkpoint, or null when there is no usable save.</summary>
        public GameSaveData Load()
        {
            LastLoadWasCorrupt = false;
            LastLoadUsedBackup = false;

            if (TryRead(_filePath, out GameSaveData data))
            {
                return data;
            }

            if (File.Exists(_filePath))
            {
                LastLoadWasCorrupt = true;
                Debug.LogWarning($"[Save] {_filePath} is unreadable. Trying the backup.");
            }

            if (TryRead(BackupPath, out data))
            {
                LastLoadUsedBackup = true;
                return data;
            }

            return null;
        }

        public bool Save(GameSaveData data)
        {
            if (data == null) return false;

            data.version = CurrentVersion;
            data.lastSavedUtc = DateTime.UtcNow.ToString("o");
            data.saveCount = Mathf.Max(0, data.saveCount) + 1;
            data.Sanitize();

            string tempPath = _filePath + ".tmp";
            try
            {
                string directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(tempPath, JsonUtility.ToJson(data, true));

                if (File.Exists(_filePath) && TryRead(_filePath, out _))
                {
                    File.Replace(tempPath, _filePath, BackupPath);
                }
                else
                {
                    // No previous file, or the previous one is damaged and not worth backing up.
                    if (File.Exists(_filePath)) File.Delete(_filePath);
                    File.Move(tempPath, _filePath);
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Save] Save failed. {exception.Message}");
                TryDelete(tempPath);
                return false;
            }
        }

        public bool Delete()
        {
            try
            {
                TryDelete(_filePath);
                TryDelete(_filePath + ".tmp");
                TryDelete(BackupPath);
                return !File.Exists(_filePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Save] Delete failed. {exception.Message}");
                return false;
            }
        }

        private static bool TryRead(string path, out GameSaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;

                data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null || data.version <= 0) return false;

                Migrate(data);
                data.Sanitize();
                return true;
            }
            catch (Exception)
            {
                data = null;
                return false;
            }
        }

        /// <summary>
        /// Upgrades older records in place. Version 1 is the first shipped format; add a step here
        /// for every bump to CurrentVersion instead of discarding the player's progress.
        /// </summary>
        private static void Migrate(GameSaveData data)
        {
            if (data.version > CurrentVersion)
            {
                Debug.LogWarning($"[Save] Save is from a newer build (v{data.version}). Reading the fields this build knows.");
            }

            // if (data.version < 2) { ...; data.version = 2; }
        }

        private static void TryDelete(string path)
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
