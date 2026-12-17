using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Persistence;
using UnityEngine;

namespace OpticalShop.Adapters.Persistence
{
    /// <summary>
    /// Storage adapter persisting JSON saves directly to Application.persistentDataPath/save_slot_01.json
    /// (or an injected basePath for isolated tests) with atomic .tmp -> File.Replace + .bak recovery
    /// semantics per Master GDD Sections 12 and 20.10.
    /// </summary>
    public class LocalLowSaveStorageAdapter : ISaveStoragePort
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private readonly string _saveDirectory;

        public string SaveDirectory => _saveDirectory;

        public LocalLowSaveStorageAdapter(string basePath = null)
        {
            _saveDirectory = !string.IsNullOrEmpty(basePath)
                ? basePath
                : UnityEngine.Application.persistentDataPath;

            if (!Directory.Exists(_saveDirectory))
            {
                Directory.CreateDirectory(_saveDirectory);
            }
        }

        public string GetPrimaryFilePath(string slotKey)
        {
            string cleanKey = SanitizeSlotKey(slotKey);
            return Path.Combine(_saveDirectory, $"{cleanKey}.json");
        }

        public string GetBackupFilePath(string slotKey)
        {
            return GetPrimaryFilePath(slotKey) + ".bak";
        }

        public string GetTempFilePath(string slotKey)
        {
            return GetPrimaryFilePath(slotKey) + ".tmp";
        }

        private static string SanitizeSlotKey(string slotKey)
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                throw new ArgumentException("Slot key cannot be empty.", nameof(slotKey));

            string cleanKey = Path.GetFileNameWithoutExtension(slotKey.Trim());
            if (string.IsNullOrWhiteSpace(cleanKey))
                throw new ArgumentException("Slot key must contain a valid file name.", nameof(slotKey));

            return cleanKey;
        }

        public void SaveAtomic(string slotKey, string payload)
        {
            if (payload == null)
                throw new ArgumentNullException(nameof(payload));

            if (!Directory.Exists(_saveDirectory))
            {
                Directory.CreateDirectory(_saveDirectory);
            }

            string targetPath = GetPrimaryFilePath(slotKey);
            string tempPath = GetTempFilePath(slotKey);
            string backupPath = GetBackupFilePath(slotKey);

            try
            {
                // 1. Write to temporary .tmp file and flush OS buffers to disk
                using (var fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(fileStream, Utf8NoBom))
                {
                    writer.Write(payload);
                    writer.Flush();
                    fileStream.Flush(true);
                }

                // 2. Atomically replace existing save (creating .bak) or move on initial save
                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, backupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }

                Debug.Log($"[SaveStorageAdapter] Atomically saved slot '{slotKey}' to {targetPath}");
            }
            catch
            {
                try
                {
                    if (File.Exists(tempPath))
                        File.Delete(tempPath);
                }
                catch
                {
                    // Best-effort cleanup of failed .tmp file
                }

                throw;
            }
        }

        public string Load(string slotKey)
        {
            string targetPath = GetPrimaryFilePath(slotKey);
            if (!File.Exists(targetPath))
                throw new FileNotFoundException($"Save file not found for slot '{slotKey}' at {targetPath}", targetPath);

            return File.ReadAllText(targetPath, Encoding.UTF8);
        }

        public bool Exists(string slotKey)
        {
            string targetPath = GetPrimaryFilePath(slotKey);
            return File.Exists(targetPath);
        }

        public bool BackupExists(string slotKey)
        {
            string backupPath = GetBackupFilePath(slotKey);
            return File.Exists(backupPath);
        }

        public string LoadBackup(string slotKey)
        {
            string backupPath = GetBackupFilePath(slotKey);
            if (!File.Exists(backupPath))
                throw new FileNotFoundException($"Backup save file not found for slot '{slotKey}' at {backupPath}", backupPath);

            return File.ReadAllText(backupPath, Encoding.UTF8);
        }

        public void Delete(string slotKey)
        {
            string targetPath = GetPrimaryFilePath(slotKey);
            string backupPath = GetBackupFilePath(slotKey);
            string tempPath = GetTempFilePath(slotKey);

            if (File.Exists(targetPath))
                File.Delete(targetPath);
            if (File.Exists(backupPath))
                File.Delete(backupPath);
            if (File.Exists(tempPath))
                File.Delete(tempPath);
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
