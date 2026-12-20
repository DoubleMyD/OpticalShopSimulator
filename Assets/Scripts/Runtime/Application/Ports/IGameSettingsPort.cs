using System;
using System.Collections.Generic;

namespace OpticalShop.Application.Ports
{
    public enum GameWindowMode
    {
        Fullscreen = 0,
        Borderless = 1,
        Windowed = 2
    }

    public enum GraphicsQualityPreset
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    public readonly struct ResolutionOption : IEquatable<ResolutionOption>
    {
        public int Width { get; }
        public int Height { get; }
        public string Label => $"{Width} x {Height}";

        public ResolutionOption(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public bool Equals(ResolutionOption other) => Width == other.Width && Height == other.Height;
        public override bool Equals(object obj) => obj is ResolutionOption other && Equals(other);
        public override int GetHashCode() => (Width * 397) ^ Height;
        public override string ToString() => Label;
    }

    /// <summary>
    /// Serializable settings DTO persisted independently of gameplay save slots (settings.json).
    /// Public fields only for UnityEngine.JsonUtility compatibility (Master GDD §20.10).
    /// Pure C# — zero UnityEngine references.
    /// </summary>
    [Serializable]
    public class GameSettingsData
    {
        public const int CurrentSchemaVersion = 1;

        public const float MinVolume = 0f;
        public const float MaxVolume = 1f;
        public const float DefaultVolume = 1f;

        public const float MinMouseSensitivity = 0.1f;
        public const float MaxMouseSensitivity = 3.0f;
        public const float DefaultMouseSensitivity = 1.0f;

        public const float MinFieldOfView = 60f;
        public const float MaxFieldOfView = 100f;
        public const float DefaultFieldOfView = 75f;

        public int SchemaVersion = CurrentSchemaVersion;

        // Audio (0..1 linear normalized)
        public float MasterVolume = DefaultVolume;
        public float MusicVolume = DefaultVolume;
        public float SfxVolume = DefaultVolume;
        public float UiVolume = DefaultVolume;

        // Controls & Camera (GDD §20.10)
        public float MouseSensitivity = DefaultMouseSensitivity;
        public bool InvertYAxis = false;
        public float FieldOfView = DefaultFieldOfView;

        // Video & Display (GDD §20.10)
        // 0x0 means "keep current/native monitor resolution" until user selects an explicit resolution.
        public int ResolutionWidth = 0;
        public int ResolutionHeight = 0;
        public GameWindowMode WindowMode = GameWindowMode.Fullscreen;
        public bool VSyncEnabled = true;
        public GraphicsQualityPreset QualityPreset = GraphicsQualityPreset.High;

        public static GameSettingsData CreateDefault()
        {
            return new GameSettingsData
            {
                SchemaVersion = CurrentSchemaVersion,
                MasterVolume = DefaultVolume,
                MusicVolume = DefaultVolume,
                SfxVolume = DefaultVolume,
                UiVolume = DefaultVolume,
                MouseSensitivity = DefaultMouseSensitivity,
                InvertYAxis = false,
                FieldOfView = DefaultFieldOfView,
                ResolutionWidth = 0,
                ResolutionHeight = 0,
                WindowMode = GameWindowMode.Fullscreen,
                VSyncEnabled = true,
                QualityPreset = GraphicsQualityPreset.High
            };
        }

        public GameSettingsData Clone()
        {
            return new GameSettingsData
            {
                SchemaVersion = SchemaVersion,
                MasterVolume = MasterVolume,
                MusicVolume = MusicVolume,
                SfxVolume = SfxVolume,
                UiVolume = UiVolume,
                MouseSensitivity = MouseSensitivity,
                InvertYAxis = InvertYAxis,
                FieldOfView = FieldOfView,
                ResolutionWidth = ResolutionWidth,
                ResolutionHeight = ResolutionHeight,
                WindowMode = WindowMode,
                VSyncEnabled = VSyncEnabled,
                QualityPreset = QualityPreset
            };
        }

        public void ClampAndSanitize()
        {
            SchemaVersion = CurrentSchemaVersion;
            MasterVolume = Clamp(MasterVolume, MinVolume, MaxVolume, DefaultVolume);
            MusicVolume = Clamp(MusicVolume, MinVolume, MaxVolume, DefaultVolume);
            SfxVolume = Clamp(SfxVolume, MinVolume, MaxVolume, DefaultVolume);
            UiVolume = Clamp(UiVolume, MinVolume, MaxVolume, DefaultVolume);

            MouseSensitivity = Clamp(MouseSensitivity, MinMouseSensitivity, MaxMouseSensitivity, DefaultMouseSensitivity);
            FieldOfView = Clamp(FieldOfView, MinFieldOfView, MaxFieldOfView, DefaultFieldOfView);

            if (ResolutionWidth < 0 || ResolutionHeight < 0)
            {
                ResolutionWidth = 0;
                ResolutionHeight = 0;
            }

            if (!Enum.IsDefined(typeof(GameWindowMode), WindowMode))
            {
                WindowMode = GameWindowMode.Fullscreen;
            }

            if (!Enum.IsDefined(typeof(GraphicsQualityPreset), QualityPreset))
            {
                QualityPreset = GraphicsQualityPreset.High;
            }
        }

        private static float Clamp(float value, float min, float max, float fallback)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return fallback;

            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }

    public interface IGameSettingsStoragePort
    {
        GameSettingsData Load();
        void Save(GameSettingsData settings);
    }

    public interface IGameSettingsApplier
    {
        IReadOnlyList<ResolutionOption> GetSupportedResolutions();
        ResolutionOption GetCurrentResolution();
        void Apply(GameSettingsData settings);
    }
}