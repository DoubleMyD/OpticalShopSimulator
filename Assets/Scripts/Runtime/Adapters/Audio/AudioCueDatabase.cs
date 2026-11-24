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

        public void PopulateAdapter(UnityAudioAdapter adapter)
        {
            if (adapter == null) return;

            foreach (var entry in _entries)
            {
                if (entry.clip != null)
                {
                    adapter.RegisterClip(entry.cueId, entry.clip, entry.defaultVolume, entry.pitchVariation);
                }
            }
        }
    }
}
