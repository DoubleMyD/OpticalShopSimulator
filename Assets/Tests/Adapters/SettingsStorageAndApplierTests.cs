using System;
using System.IO;
using NUnit.Framework;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Settings;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    [TestFixture]
    public class SettingsStorageAndApplierTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "OpticalShop_SettingsTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
            {
                try { Directory.Delete(_tempDir, recursive: true); } catch { }
            }
        }

        [Test]
        public void Given_SettingsStorage_When_SavedTwiceAndPrimaryCorrupted_Then_RecoversFromBackup()
        {
            var storage = new LocalLowGameSettingsStorageAdapter(_tempDir);

            var first = GameSettingsData.CreateDefault();
            first.MouseSensitivity = 1.75f;
            first.InvertYAxis = true;
            first.FieldOfView = 88f;
            storage.Save(first);

            var second = first.Clone();
            second.MouseSensitivity = 2.25f;
            second.MasterVolume = 0.6f;
            storage.Save(second);

            Assert.IsTrue(File.Exists(storage.SettingsFilePath));
            Assert.IsTrue(File.Exists(storage.BackupFilePath));
            Assert.IsFalse(File.Exists(storage.TempFilePath));

            var loaded = storage.Load();
            Assert.AreEqual(2.25f, loaded.MouseSensitivity, 0.001f);
            Assert.AreEqual(0.6f, loaded.MasterVolume, 0.001f);
            Assert.IsTrue(loaded.InvertYAxis);

            // Corrupt primary file and verify transparent .bak recovery
            File.WriteAllText(storage.SettingsFilePath, "{corrupt_json");
            var recovered = storage.Load();
            Assert.AreEqual(1.75f, recovered.MouseSensitivity, 0.001f);
            Assert.AreEqual(88f, recovered.FieldOfView, 0.001f);
        }

        [Test]
        public void Given_AudioAndVideoMappings_When_Converted_Then_ReturnsExpectedBounds()
        {
            Assert.AreEqual(-80f, UnityGameSettingsApplier.LinearToDecibels(0f), 0.001f);
            Assert.AreEqual(0f, UnityGameSettingsApplier.LinearToDecibels(1f), 0.001f);
            Assert.AreEqual(-6.0206f, UnityGameSettingsApplier.LinearToDecibels(0.5f), 0.01f);

            Assert.AreEqual(0, UnityGameSettingsApplier.MapQualityPresetToUnityLevel(GraphicsQualityPreset.Low, 6));
            Assert.AreEqual(2, UnityGameSettingsApplier.MapQualityPresetToUnityLevel(GraphicsQualityPreset.Medium, 6));
            Assert.AreEqual(5, UnityGameSettingsApplier.MapQualityPresetToUnityLevel(GraphicsQualityPreset.High, 6));

            Assert.AreEqual(FullScreenMode.ExclusiveFullScreen, UnityGameSettingsApplier.MapWindowMode(GameWindowMode.Fullscreen));
            Assert.AreEqual(FullScreenMode.FullScreenWindow, UnityGameSettingsApplier.MapWindowMode(GameWindowMode.Borderless));
            Assert.AreEqual(FullScreenMode.Windowed, UnityGameSettingsApplier.MapWindowMode(GameWindowMode.Windowed));
        }

        [Test]
        public void Given_PlayerController_When_ApplierRuns_Then_UpdatesSensitivityAndInvertYLive()
        {
            var playerGo = new GameObject("SettingsTestPlayer");
            int originalVSync = QualitySettings.vSyncCount;
            int originalQuality = QualitySettings.GetQualityLevel();

            try
            {
                var player = playerGo.AddComponent<CPlayerController>();
                var cam = playerGo.GetComponent<CCameraController>() ?? playerGo.AddComponent<CCameraController>();

                var applier = new UnityGameSettingsApplier(
                    audioMixer: null,
                    playerResolver: () => player,
                    fovApplierOverride: _ => { },
                    applyDisplaySettings: false);

                var data = GameSettingsData.CreateDefault();
                data.MouseSensitivity = 2.4f;
                data.InvertYAxis = true;

                applier.Apply(data);

                Assert.AreEqual(2.4f, player.RotationSpeed, 0.001f);
                Assert.IsTrue(player.InvertYAxis);
                Assert.AreEqual(2.4f, cam.RotationSpeed, 0.001f);
                Assert.IsTrue(cam.InvertYAxis);
            }
            finally
            {
                QualitySettings.vSyncCount = originalVSync;
                QualitySettings.SetQualityLevel(originalQuality, applyExpensiveChanges: false);
                UnityEngine.Object.DestroyImmediate(playerGo);
            }
        }
    }
}