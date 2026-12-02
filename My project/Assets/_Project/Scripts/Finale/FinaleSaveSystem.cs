using System;
using System.IO;
using UnityEngine;

namespace EndlessHallway.Finale
{
    /// <summary>
    /// Minimal, dependency-free JSON persistence for the finale. Writes atomically through a
    /// temporary file so a crash during save cannot leave a half-written ending record.
    /// </summary>
    public sealed class FinaleSaveSystem
    {
        public const int CurrentVersion = 1;
        public const string DefaultFileName = "marrow_point_finale.json";

        private readonly string _filePath;

        public string FilePath => _filePath;
        public bool LastOperationSucceeded { get; private set; }
        public bool LastLoadWasCorrupt { get; private set; }

        public FinaleSaveSystem(string filePath = null)
        {
            _filePath = string.IsNullOrWhiteSpace(filePath)
                ? Path.Combine(Application.persistentDataPath, DefaultFileName)
                : filePath;
        }

        public static string GetDefaultFilePath()
        {
            return Path.Combine(Application.persistentDataPath, DefaultFileName);
        }

        public bool Exists()
        {
            return !string.IsNullOrWhiteSpace(_filePath) && File.Exists(_filePath);
        }

        public FinaleSaveData Load()
        {
            LastLoadWasCorrupt = false;
            LastOperationSucceeded = false;

            if (!Exists())
            {
                LastOperationSucceeded = true;
                return new FinaleSaveData();
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    LastLoadWasCorrupt = true;
                    LastOperationSucceeded = true;
                    return new FinaleSaveData();
                }

                FinaleSaveData data = JsonUtility.FromJson<FinaleSaveData>(json);
                if (data == null)
                {
                    LastLoadWasCorrupt = true;
                    LastOperationSucceeded = true;
                    return new FinaleSaveData();
                }

                if (data.version <= 0)
                {
                    data.version = CurrentVersion;
                }

                LastOperationSucceeded = true;
                return data;
            }
            catch (Exception exception)
            {
                LastLoadWasCorrupt = true;
                LastOperationSucceeded = true;
                Debug.LogWarning($"[Finale] Save file could not be read. Starting with clean finale state. {exception.Message}");
                return new FinaleSaveData();
            }
        }

        public bool Save(FinaleSaveData data)
        {
            LastOperationSucceeded = false;
            if (data == null)
            {
                return false;
            }

            data.version = CurrentVersion;
            data.lastSavedUtc = DateTime.UtcNow.ToString("o");
            data.saveCount = Mathf.Max(0, data.saveCount) + 1;

            string directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _filePath + ".tmp";
            string backupPath = _filePath + ".bak";

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tempPath, json);

                if (File.Exists(_filePath))
                {
                    File.Replace(tempPath, _filePath, backupPath);
                }
                else
                {
                    File.Move(tempPath, _filePath);
                }

                if (File.Exists(backupPath))
                {
                    File.Delete(backupPath);
                }

                LastOperationSucceeded = true;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Finale] Save failed. {exception.Message}");
                TryCleanup(tempPath);
                return false;
            }
        }

        public bool Delete()
        {
            LastOperationSucceeded = false;
            try
            {
                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }

                TryCleanup(_filePath + ".tmp");
                TryCleanup(_filePath + ".bak");
                LastOperationSucceeded = true;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Finale] Save delete failed. {exception.Message}");
                return false;
            }
        }

        private static void TryCleanup(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Cleanup is best effort. The primary state has already been reported.
            }
        }
    }
}
