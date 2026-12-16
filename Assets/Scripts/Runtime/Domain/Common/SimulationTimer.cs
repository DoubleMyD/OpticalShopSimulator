using System;

namespace OpticalShop.Domain.Common
{
    /// <summary>
    /// Deterministic, pure C# countdown/progress timer driven via explicit <see cref="Tick(float)"/> steps.
    /// </summary>
    public class SimulationTimer : ISimulationTickable
    {
        public float Duration { get; private set; }
        public float Elapsed { get; private set; }
        public float Remaining => Math.Max(0f, Duration - Elapsed);
        public float NormalizedProgress => Duration <= 0f ? 1f : Math.Max(0f, Math.Min(1f, Elapsed / Duration));
        public bool IsRunning { get; private set; }
        public bool IsCompleted => Elapsed >= Duration;

        public SimulationTimer(float durationSeconds, bool autoStart = true)
        {
            if (durationSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Duration cannot be negative.");
            }

            Duration = durationSeconds;
            Elapsed = 0f;
            IsRunning = autoStart && durationSeconds > 0f;
        }

        public void Start()
        {
            if (!IsCompleted)
            {
                IsRunning = true;
            }
        }

        public void Pause()
        {
            IsRunning = false;
        }

        public void Reset(float? newDurationSeconds = null, bool autoStart = false)
        {
            if (newDurationSeconds.HasValue)
            {
                if (newDurationSeconds.Value < 0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(newDurationSeconds), "Duration cannot be negative.");
                }

                Duration = newDurationSeconds.Value;
            }

            Elapsed = 0f;
            IsRunning = autoStart && Duration > 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!IsRunning || IsCompleted || deltaTime <= 0f)
            {
                return;
            }

            Elapsed = Math.Min(Duration, Elapsed + deltaTime);
            if (Elapsed >= Duration)
            {
                IsRunning = false;
            }
        }
    }
}
