using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Audio
{
    /// <summary>
    /// Audio adapter translating domain SoundCueId events into Unity AudioSource playback.
    /// Implements IAudioPort per GDD Section 15 with pitch variation and mixer routing support.
    /// </summary>
    public class UnityAudioAdapter : IAudioPort
    {
        private class CueSetting
        {
            public AudioClip Clip;
            public float DefaultVolume = 1f;
            public float PitchVariation = 0f;
        }

        private readonly AudioSource _audioSource;
        private readonly Dictionary<SoundCueId, CueSetting> _settingsMap = new Dictionary<SoundCueId, CueSetting>();

        public UnityAudioAdapter(AudioSource audioSource = null)
        {
            _audioSource = audioSource;
        }

        public void RegisterClip(SoundCueId cueId, AudioClip clip, float defaultVolume = 1f, float pitchVariation = 0f)
        {
            if (clip != null)
            {
                _settingsMap[cueId] = new CueSetting
                {
                    Clip = clip,
                    DefaultVolume = Mathf.Clamp01(defaultVolume > 0 ? defaultVolume : 1f),
                    PitchVariation = Mathf.Clamp(pitchVariation, 0f, 0.5f)
                };
            }
        }

        public void PlayCue(SoundCueId cueId, float volume = 1f)
        {
            if (_settingsMap.TryGetValue(cueId, out var setting) && setting.Clip != null)
            {
                float finalVolume = Mathf.Clamp01(volume * setting.DefaultVolume);
                float originalPitch = _audioSource != null ? _audioSource.pitch : 1f;

                if (setting.PitchVariation > 0f && _audioSource != null)
                {
                    float offset = UnityEngine.Random.Range(-setting.PitchVariation, setting.PitchVariation);
                    _audioSource.pitch = Mathf.Clamp(originalPitch + offset, 0.5f, 1.5f);
                }

                if (_audioSource != null)
                {
                    _audioSource.PlayOneShot(setting.Clip, finalVolume);
                    _audioSource.pitch = originalPitch;
                }
                else if (Camera.main != null)
                {
                    AudioSource.PlayClipAtPoint(setting.Clip, Camera.main.transform.position, finalVolume);
                }
            }
            else
            {
                // Fallback log for missing audio mappings during development
                Debug.Log($"[AudioAdapter] PlayCue triggered: {cueId} (Vol: {volume:F2})");
            }
        }
    }
}
