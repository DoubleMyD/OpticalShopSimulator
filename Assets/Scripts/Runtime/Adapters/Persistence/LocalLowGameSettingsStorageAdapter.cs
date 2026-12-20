using System;
using System.IO;
using System.Text;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Persistence
{
    /// <summary>
    /// Persists user settings to Application.persistentDataPath/settings.json (or an injected directory
    /// for isolated tests) using atomic .tmp -> replace + .bak recovery.
    /// Completely independent of gameplay save_slot_01.json.
    /// </summary>
    public class LocalLowGameSettingsStorageAdapter : IGameSettingsStoragePort
    {
        public const string DefaultFileName = "settings.json";

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private readonly string _directory;
        private readonly string _fileName;
        private readonly IJsonSerializerPort _serializer;

        public string SettingsFilePath => Path.Combine(_directory, _fileName);
        public string BackupFilePath => SettingsFilePath + ".bak";
        public string TempFilePath => SettingsFilePath + ".tmp";

        public LocalLowGameSettingsStorageAdapter(
            string baseDirectory = null,
            IJsonSerializerPort serializer = null,
            string fileName = DefaultFileName)
        {
            _directory = !string.IsNullOrWhiteSpace(baseDirectory)
                ? baseDirectory
                : UnityEngine.Application.persistentDataPath;
            _fileName = string.IsNullOrWhiteSpace(fileName) ? DefaultFileName : fileName.Trim();
            _serializer = serializer ?? new JsonSerializerAdapter(prettyPrint: true);
        }

        public GameSettingsData Load()
        {
            if (TryReadFile(SettingsFilePath, out var primary))
                return primary;

            if (TryReadFile(BackupFilePath, out var backup))
                return backup;

            return GameSettingsData.CreateDefault();
        }

        public void Save(GameSettingsData settings)
        {
            var sanitized = settings != null ? settings.Clone() : GameSettingsData.CreateDefault();
            sanitized.ClampAndSanitize();

            if (!Directory.Exists(_directory))
            {
                Directory.CreateDirectory(_directory);
            }

            string payload = _serializer.Serialize(sanitized);
            string targetPath = SettingsFilePath;
            string tempPath = TempFilePath;
            string backupPath = BackupFilePath;

            try
            {
                using (var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(stream, Utf8NoBom))
                {
                    writer.Write(payload);
                    writer.Flush();
                    stream.Flush(true);
                }

                if (File.Exists(targetPath))
                {
                    File.Replace(tempPath, targetPath, backupPath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(tempPath, targetPath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SettingsStorage] Failed to save settings to '{targetPath}': {ex.Message}");
                TryDeleteTemp(tempPath);
            }
        }

        private bool TryReadFile(string path, out GameSettingsData data)
        {
            data = null;
            if (!File.Exists(path))
                return false;

            try
            {
                string json = File.ReadAllText(path, Utf8NoBom);
                if (string.IsNullOrWhiteSpace(json))
                    return false;

                var parsed = _serializer.Deserialize<GameSettingsData>(json);
                if (parsed == null || parsed.SchemaVersion <= 0)
                    return false;

                parsed.ClampAndSanitize();
                data = parsed;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SettingsStorage] Failed to read '{path}': {ex.Message}");
                return false;
            }
        }

        private static void TryDeleteTemp(string tempPath)
        {
            try
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }
            catch
            {
                // Best-effort cleanup
            }
        }
    }
}