using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using UnityEngine;
using UnityEngine.Audio;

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
            public AudioMixerGroup MixerGroup;
        }

        private readonly AudioSource _audioSource;
        private readonly AudioMixerGroup _defaultMixerGroup;
        private readonly Dictionary<SoundCueId, CueSetting> _settingsMap = new Dictionary<SoundCueId, CueSetting>();
        // ponytail: single source per cue (no pool, deferred per 01) — retriggering a cue cuts its own tail; StopCue cannot reach one-shots on the injected source or on temp one-shot sources. Upgrade to a small pool + per-cue source list if overlap becomes audible.
        private readonly Dictionary<SoundCueId, AudioSource> _followSources = new Dictionary<SoundCueId, AudioSource>();
        private readonly Dictionary<SoundCueId, int> _lastClipIndex = new Dictionary<SoundCueId, int>();
        [SerializeField] private bool _logMissingClips = false;

        public UnityAudioAdapter(AudioSource audioSource = null, bool logMissingClips = false)
        {
            _audioSource = audioSource;
            _defaultMixerGroup = audioSource != null ? audioSource.outputAudioMixerGroup : null;
            _logMissingClips = logMissingClips;
        }

        public void RegisterClip(
            SoundCueId cueId,
            AudioClip clip,
            float defaultVolume = 1f,
            float pitchVariation = 0f,
            AudioMixerGroup mixerGroup = null)
        {
            RegisterClips(cueId, clip != null ? new[] { clip } : null, defaultVolume, pitchVariation, mixerGroup);
        }

        public void RegisterClips(
            SoundCueId cueId,
            AudioClip[] clips,
            float defaultVolume = 1f,
            float pitchVariation = 0f,
            AudioMixerGroup mixerGroup = null)
        {
            var validList = new List<AudioClip>();
            if (clips != null)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null)
                    {
                        validList.Add(clips[i]);
                    }
                }
            }

            var validClips = validList.ToArray();
            _settingsMap[cueId] = new CueSetting
            {
                Clip = validClips.Length > 0 ? validClips[0] : null,
                Clips = validClips,
                DefaultVolume = Mathf.Clamp01(defaultVolume > 0f ? defaultVolume : 1f),
                PitchVariation = Mathf.Clamp(pitchVariation, 0f, 0.5f),
                MixerGroup = mixerGroup
            };
        }

        public bool TryGetRegisteredMixerGroup(SoundCueId cueId, out AudioMixerGroup mixerGroup)
        {
            if (_settingsMap.TryGetValue(cueId, out var setting) && setting != null)
            {
                mixerGroup = setting.MixerGroup ?? _defaultMixerGroup;
                return true;
            }

            mixerGroup = _defaultMixerGroup;
            return false;
        }

        public bool HasPlayableClip(SoundCueId cueId)
        {
            return _settingsMap.TryGetValue(cueId, out var setting)
                && setting != null
                && setting.Clips != null
                && setting.Clips.Length > 0;
        }

        // Interface implementation (2D only); positional surface is the 4-arg overload below
        // plus UnityAudioAdapterExtensions.PlayCue for IAudioPort-typed callers.
        public void PlayCue(SoundCueId cueId, float volume = 1f)
        {
            PlayCue(cueId, volume, null, null);
        }

        // No defaults here: the 2-arg overload above is the unique match for PlayCue(cueId, volume).
        public void PlayCue(SoundCueId cueId, float volume, Vector3? position, Transform follow)
        {
            if (!_settingsMap.TryGetValue(cueId, out var setting) || setting == null || setting.Clips == null || setting.Clips.Length == 0)
            {
                if (_logMissingClips)
                {
                    string groupName = setting != null && setting.MixerGroup != null ? setting.MixerGroup.name : "Default";
                    Debug.Log($"[AudioAdapter] PlayCue triggered (unmapped/no clip): {cueId} (Vol: {volume:F2}, MixerGroup: {groupName})");
                }
                return;
            }

            float finalVolume = Mathf.Clamp01(volume * setting.DefaultVolume);
            AudioClip clip = PickClip(cueId, setting);
            if (clip == null)
            {
                if (_logMissingClips)
                {
                    Debug.Log($"[AudioAdapter] PlayCue skipped (null clip): {cueId} (Vol: {volume:F2})");
                }
                return;
            }

            if (follow != null)
            {
                PlayAttached(cueId, setting, clip, finalVolume, follow);
            }
            else if (position.HasValue)
            {
                PlayAtPosition(cueId, setting, clip, finalVolume, position.Value);
            }
            else
            {
                Play2D(cueId, setting, clip, finalVolume);
            }
        }

        public void StopCue(SoundCueId cueId)
        {
            if (_followSources.TryGetValue(cueId, out var followSource))
            {
                if (followSource != null)
                {
                    if (UnityEngine.Application.isPlaying)
                    {
                        UnityEngine.Object.Destroy(followSource.gameObject);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(followSource.gameObject);
                    }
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

        private void Play2D(SoundCueId cueId, CueSetting setting, AudioClip clip, float finalVolume)
        {
            var targetGroup = setting.MixerGroup ?? _defaultMixerGroup;
            if (_audioSource != null)
            {
                _audioSource.outputAudioMixerGroup = targetGroup;
                float originalPitch = _audioSource.pitch;

                if (setting.PitchVariation > 0f)
                {
                    float offset = UnityEngine.Random.Range(-setting.PitchVariation, setting.PitchVariation);
                    _audioSource.pitch = Mathf.Clamp(originalPitch + offset, 0.5f, 1.5f);
                }

                _audioSource.PlayOneShot(clip, finalVolume);
                _audioSource.pitch = originalPitch;
                return;
            }

            Vector3 fallbackPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            PlayOneShotTempSource(cueId, setting, clip, finalVolume, fallbackPos, spatialBlend: 0f);
        }

        private void PlayAtPosition(SoundCueId cueId, CueSetting setting, AudioClip clip, float finalVolume, Vector3 position)
        {
            PlayOneShotTempSource(cueId, setting, clip, finalVolume, position, spatialBlend: 1f);
        }

        private void PlayOneShotTempSource(
            SoundCueId cueId,
            CueSetting setting,
            AudioClip clip,
            float finalVolume,
            Vector3 position,
            float spatialBlend)
        {
            var go = new GameObject($"[CueOneShot:{cueId}]");
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = finalVolume;
            source.spatialBlend = spatialBlend;
            source.outputAudioMixerGroup = setting.MixerGroup ?? _defaultMixerGroup;
            if (setting.PitchVariation > 0f)
            {
                float offset = UnityEngine.Random.Range(-setting.PitchVariation, setting.PitchVariation);
                source.pitch = Mathf.Clamp(1f + offset, 0.5f, 1.5f);
            }

            source.Play();
            if (UnityEngine.Application.isPlaying)
            {
                float duration = clip.length / Mathf.Max(0.1f, Mathf.Abs(source.pitch)) + 0.1f;
                UnityEngine.Object.Destroy(go, duration);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private void PlayAttached(SoundCueId cueId, CueSetting setting, AudioClip clip, float finalVolume, Transform follow)
        {
            var targetGroup = setting.MixerGroup ?? _defaultMixerGroup;

            // Attach-and-follow: one looping AudioSource parented to the target, mirroring legacy AttachedTo.
            if (_followSources.TryGetValue(cueId, out var existing) && existing != null)
            {
                existing.clip = clip;
                existing.volume = finalVolume;
                existing.outputAudioMixerGroup = targetGroup;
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
            source.loop = false;
            source.volume = finalVolume;
            source.spatialBlend = 1f;
            source.outputAudioMixerGroup = targetGroup;
            source.Play();
            _followSources[cueId] = source;
        }
    }
}
