using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Audio
{
    /// <summary>
    /// Positional audio surface for IAudioPort. Lives in the Adapters assembly because
    /// OpticalShop.Application has noEngineReferences and cannot name Vector3/Transform.
    /// Null position = 2D behavior; follow = attached looping source (mutually exclusive
    /// with position — position wins if both are given, mirroring legacy SoundRequestBuilder).
    /// </summary>
    public static class UnityAudioAdapterExtensions
    {
        public static void PlayCue(this IAudioPort port, SoundCueId cueId, float volume, Vector3? position, Transform? follow)
        {
            if (port is UnityAudioAdapter adapter)
            {
                adapter.PlayCue(cueId, volume, position, follow);
                return;
            }

            // Other IAudioPort implementations only expose the 2D surface; degrade gracefully.
            port.PlayCue(cueId, volume);
        }
    }
}