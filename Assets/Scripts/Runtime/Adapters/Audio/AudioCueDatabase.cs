using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace OpticalShop.Adapters.Audio
{
    [Serializable]
    public struct SoundCueEntry
    {
        public SoundCueId cueId;
        public AudioClip clip;
        [Range(0f, 1f)] public float defaultVolume;
        [Range(0f, 0.5f)] public float pitchVariation;

        // Multi-clip variants (Footstep x9, Eliminated x4). Empty/absent for single-clip cues.
        public List<AudioClip> clips;
    }

    /// <summary>
    /// ScriptableObject database defining audio clip bindings and mixing parameters
    /// for all GDD Section 15 SoundCueId events.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioCueDatabase", menuName = "OpticalShop/Audio Cue Database")]
    public class AudioCueDatabase : ScriptableObject
    {
        [SerializeField] private List<SoundCueEntry> _entries = new List<SoundCueEntry>();

        public IReadOnlyList<SoundCueEntry> Entries => _entries;

        public void SetEntries(List<SoundCueEntry> entries)
        {
            _entries = entries ?? new List<SoundCueEntry>();
        }

        public void AddEntry(SoundCueId cueId, AudioClip clip, float defaultVolume = 1f, float pitchVariation = 0f)
        {
            _entries.Add(new SoundCueEntry
            {
                cueId = cueId,
                clip = clip,
                defaultVolume = Mathf.Clamp01(defaultVolume),
                pitchVariation = Mathf.Clamp(pitchVariation, 0f, 0.5f)
            });
        }

        public void PopulateAdapter(UnityAudioAdapter adapter)
        {
            if (adapter == null) return;

            foreach (var entry in _entries)
            {
                if (entry.clips != null && entry.clips.Count > 0)
                {
                    adapter.RegisterClips(entry.cueId, entry.clips.ToArray(), entry.defaultVolume, entry.pitchVariation);
                }
                else if (entry.clip != null)
                {
                    adapter.RegisterClip(entry.cueId, entry.clip, entry.defaultVolume, entry.pitchVariation);
                }
            }
        }
    }
}
