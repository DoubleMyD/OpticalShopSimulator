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
            public AudioClip[] Clips;
            public float DefaultVolume = 1f;
            public float PitchVariation = 0f;
        }

        private readonly AudioSource _audioSource;
        private readonly Dictionary<SoundCueId, CueSetting> _settingsMap = new Dictionary<SoundCueId, CueSetting>();
        // ponytail: single source per cue (no pool, deferred per 01) — retriggering a cue cuts its own tail; StopCue cannot reach one-shots on the injected source or on PlayClipAtPoint's throwaway sources. Upgrade to a small pool + per-cue source list if overlap becomes audible.
        private readonly Dictionary<SoundCueId, AudioSource> _followSources = new Dictionary<SoundCueId, AudioSource>();
        private readonly Dictionary<SoundCueId, int> _lastClipIndex = new Dictionary<SoundCueId, int>();

        public UnityAudioAdapter(AudioSource audioSource = null)
        {
            _audioSource = audioSource;
        }

        public void RegisterClip(SoundCueId cueId, AudioClip clip, float defaultVolume = 1f, float pitchVariation = 0f)
        {
            RegisterClips(cueId, clip != null ? new[] { clip } : null, defaultVolume, pitchVariation);
        }

        public void RegisterClips(SoundCueId cueId, AudioClip[] clips, float defaultVolume = 1f, float pitchVariation = 0f)
        {
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            _settingsMap[cueId] = new CueSetting
            {
                Clip = clips[0],
                Clips = clips,
                DefaultVolume = Mathf.Clamp01(defaultVolume > 0 ? defaultVolume : 1f),
                PitchVariation = Mathf.Clamp(pitchVariation, 0f, 0.5f)
            };
        }

        // Interface implementation (2D only); positional surface is the 4-arg overload below
        // plus UnityAudioAdapterExtensions.PlayCue for IAudioPort-typed callers.
        public void PlayCue(SoundCueId cueId, float volume = 1f)
        {
            PlayCue(cueId, volume, null, null);
        }

        // No defaults here: the 2-arg overload above is the unique match for PlayCue(cueId, volume).
        public void PlayCue(SoundCueId cueId, float volume, Vector3? position, Transform? follow)
        {
            if (!_settingsMap.TryGetValue(cueId, out var setting) || setting.Clips == null || setting.Clips.Length == 0)
            {
                // Fallback log for missing audio mappings during development
                Debug.Log($"[AudioAdapter] PlayCue triggered: {cueId} (Vol: {volume:F2})");
                return;
            }

            float finalVolume = Mathf.Clamp01(volume * setting.DefaultVolume);
            AudioClip clip = PickClip(cueId, setting);

            if (follow != null)
            {
                PlayAttached(cueId, setting, clip, finalVolume, follow);
            }
            else if (position.HasValue)
            {
                PlayAtPosition(setting, clip, finalVolume, position.Value);
            }
            else
            {
                Play2D(setting, clip, finalVolume);
            }
        }

        public void StopCue(SoundCueId cueId)
        {
            if (_followSources.TryGetValue(cueId, out var followSource))
            {
                if (followSource != null)
                {
                    UnityEngine.Object.Destroy(followSource.gameObject);
                }

                _followSources.Remove(cueId);
            }
        }

        private AudioClip PickClip(SoundCueId cueId, CueSetting setting)
        {
            if (setting.Clips.Length == 1)
            {
                return setting.Clips[0];
            }

            // Random-not-last, matching legacy SoundDef.RandomNotLast playback.
            int index = UnityEngine.Random.Range(0, setting.Clips.Length);
            if (_lastClipIndex.TryGetValue(cueId, out int last) && last == index)
            {
                index = (index + 1) % setting.Clips.Length;
            }

            _lastClipIndex[cueId] = index;
            return setting.Clips[index];
        }

        private void Play2D(CueSetting setting, AudioClip clip, float finalVolume)
        {
            float originalPitch = _audioSource != null ? _audioSource.pitch : 1f;

            if (setting.PitchVariation > 0f && _audioSource != null)
            {
                float offset = UnityEngine.Random.Range(-setting.PitchVariation, setting.PitchVariation);
                _audioSource.pitch = Mathf.Clamp(originalPitch + offset, 0.5f, 1.5f);
            }

            if (_audioSource != null)
            {
                _audioSource.PlayOneShot(clip, finalVolume);
                _audioSource.pitch = originalPitch;
            }
            else if (Camera.main != null)
            {
                AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, finalVolume);
            }
        }

        private void PlayAtPosition(CueSetting setting, AudioClip clip, float finalVolume, Vector3 position)
        {
            AudioSource.PlayClipAtPoint(clip, position, finalVolume);
        }

        private void PlayAttached(SoundCueId cueId, CueSetting setting, AudioClip clip, float finalVolume, Transform follow)
        {
            // Attach-and-follow: one looping AudioSource parented to the target, mirroring legacy AttachedTo.
            if (_followSources.TryGetValue(cueId, out var existing) && existing != null)
            {
                existing.clip = clip;
                existing.volume = finalVolume;
                existing.transform.SetParent(follow);
                existing.transform.localPosition = Vector3.zero;
                existing.transform.localRotation = Quaternion.identity;
                if (!existing.isPlaying)
                {
                    existing.Play();
                }

                return;
            }

            var followGo = new GameObject($"[CueFollow:{cueId}]");
            followGo.transform.SetParent(follow);
            followGo.transform.localPosition = Vector3.zero;
            var source = followGo.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = finalVolume;
            source.spatialBlend = 1f;
            source.Play();
            _followSources[cueId] = source;
        }
    }
}
