using System;
using System.Collections.Generic;
using System.IO;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Persistence;
using UnityEngine;

namespace OpticalShop.Adapters.Persistence
{
    /// <summary>
    /// Storage adapter persisting JSON saves to %APPDATA%/LocalLow/[Studio]/OpticalShopSimulator/Saves
    /// with atomic .tmp file swap semantics to prevent partial write corruptions (GDD Section 12 & 15.3).
    /// </summary>
    public class LocalLowSaveStorageAdapter : ISaveStoragePort
    {
        private readonly string _saveDirectory;

        public LocalLowSaveStorageAdapter(string customDirectory = null)
        {
            _saveDirectory = !string.IsNullOrEmpty(customDirectory)
                ? customDirectory
                : Path.Combine(UnityEngine.Application.persistentDataPath, "Saves");

            if (!Directory.Exists(_saveDirectory))
            {
                Directory.CreateDirectory(_saveDirectory);
            }
        }

        private string GetFilePath(string slotKey)
        {
            string cleanKey = Path.GetFileNameWithoutExtension(slotKey);
            return Path.Combine(_saveDirectory, $"{cleanKey}.json");
        }

        public void SaveAtomic(string slotKey, string payload)
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                throw new ArgumentException("Slot key cannot be empty.", nameof(slotKey));

            string targetPath = GetFilePath(slotKey);
            string tempPath = targetPath + ".tmp";

            // 1. Write to temporary file with explicit flush
            using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(fileStream))
            {
                writer.Write(payload);
                writer.Flush();
                fileStream.Flush(true);
            }

            // 2. Atomic swap
            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }
            File.Move(tempPath, targetPath);

            Debug.Log($"[SaveStorageAdapter] Atomically saved slot '{slotKey}' to {targetPath}");
        }

        public string Load(string slotKey)
        {
            string targetPath = GetFilePath(slotKey);
            if (!File.Exists(targetPath))
                throw new FileNotFoundException($"Save file not found for slot '{slotKey}' at {targetPath}");

            return File.ReadAllText(targetPath);
        }

        public bool Exists(string slotKey)
        {
            string targetPath = GetFilePath(slotKey);
            return File.Exists(targetPath);
        }

        public void Delete(string slotKey)
        {
            string targetPath = GetFilePath(slotKey);
            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }
        }

        public IReadOnlyList<SaveSlotMetadata> GetAvailableSlots()
        {
            var list = new List<SaveSlotMetadata>();
            if (!Directory.Exists(_saveDirectory)) return list;

            var files = Directory.GetFiles(_saveDirectory, "*.json");
            foreach (var file in files)
            {
                try
                {
                    string slotKey = Path.GetFileNameWithoutExtension(file);
                    var fi = new FileInfo(file);
                    list.Add(new SaveSlotMetadata(
                        slotKey,
                        $"Slot: {slotKey}",
                        inGameDay: 1,
                        walletBalance: 0m,
                        reputationLevel: 1,
                        reputationXP: 0,
                        savedTimestampUtc: fi.LastWriteTimeUtc
                    ));
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveStorageAdapter] Could not read metadata for {file}: {ex.Message}");
                }
            }

            return list;
        }
    }
}
