using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using UnityEngine;
using UnityEngine.Audio;

namespace OpticalShop.Adapters.Audio
{
    public enum AudioMixerChannel
    {
        Master = 0,
        SfxStationsSnellen = 1,
        SfxStationsCutter = 2,
        SfxStationsRepair = 3,
        SfxStationsCashRegister = 4,
        SfxStationsMaintenance = 5,
        SfxAmbience = 6,
        SfxAmbienceExterior = 7,
        SfxUi = 8,
        SfxFootsteps = 9
    }

    public static class AudioMixerChannelPaths
    {
        public static string GetPath(AudioMixerChannel channel)
        {
            switch (channel)
            {
                case AudioMixerChannel.SfxStationsSnellen:
                    return "SFX_Stations/Snellen";
                case AudioMixerChannel.SfxStationsCutter:
                    return "SFX_Stations/Cutter";
                case AudioMixerChannel.SfxStationsRepair:
                    return "SFX_Stations/Repair";
                case AudioMixerChannel.SfxStationsCashRegister:
                    return "SFX_Stations/CashRegister";
                case AudioMixerChannel.SfxStationsMaintenance:
                    return "SFX_Stations/Maintenance";
                case AudioMixerChannel.SfxAmbience:
                    return "SFX_Ambience";
                case AudioMixerChannel.SfxAmbienceExterior:
                    return "SFX_Ambience/Exterior";
                case AudioMixerChannel.SfxUi:
                    return "SFX_UI";
                case AudioMixerChannel.SfxFootsteps:
                    return "Footsteps";
                case AudioMixerChannel.Master:
                default:
                    return "Master";
            }
        }

        public static AudioMixerChannel GetDefaultChannelForCue(SoundCueId cueId)
        {
            switch (cueId)
            {
                case SoundCueId.OccluderSlide:
                case SoundCueId.TrialLensInsert:
                case SoundCueId.AxisDialDetent:
                case SoundCueId.FocusPerfectTone:
                case SoundCueId.ExamCompletedChime:
                    return AudioMixerChannel.SfxStationsSnellen;

                case SoundCueId.CutterHeadSnap:
                case SoundCueId.CutterHumOptimal:
                case SoundCueId.CutterScreechWorn:
                case SoundCueId.CutterShatter:
                    return AudioMixerChannel.SfxStationsCutter;

                case SoundCueId.RepairScrewDriver:
                case SoundCueId.RepairBendCreak:
                case SoundCueId.RepairPartSnap:
                case SoundCueId.RepairSlip:
                case SoundCueId.RepairComplete:
                    return AudioMixerChannel.SfxStationsRepair;

                case SoundCueId.ImpulsePick:
                case SoundCueId.CashDrop:
                case SoundCueId.CashDrawerKaChing:
                case SoundCueId.CoinPick:
                case SoundCueId.BillPick:
                case SoundCueId.POSBeep:
                case SoundCueId.ReceiptPrint:
                    return AudioMixerChannel.SfxStationsCashRegister;

                case SoundCueId.GraffitiScrub:
                case SoundCueId.GraffitiSpray:
                    return AudioMixerChannel.SfxStationsMaintenance;

                case SoundCueId.DoorBellChime:
                case SoundCueId.SignFlip:
                case SoundCueId.ClosingBell:
                case SoundCueId.CustomerWalkout:
                case SoundCueId.SleepSnore:
                    return AudioMixerChannel.SfxAmbience;

                case SoundCueId.SecurityWhistle:
                case SoundCueId.PatrolWhistle:
                case SoundCueId.SabotageSpray:
                case SoundCueId.SabotageGlue:
                case SoundCueId.SabotageLabelSwap:
                case SoundCueId.SabotageSuccess:
                case SoundCueId.BouncerLeave:
                    return AudioMixerChannel.SfxAmbienceExterior;

                case SoundCueId.LevelUp:
                case SoundCueId.Eliminated:
                    return AudioMixerChannel.SfxUi;

                case SoundCueId.Footstep:
                    return AudioMixerChannel.SfxFootsteps;

                default:
                    return AudioMixerChannel.Master;
            }
        }
    }

    [Serializable]
    public struct AudioMixerChannelRoute
    {
        public AudioMixerChannel channel;
        public string gddChannelPath;
        public AudioMixerGroup mixerGroup;
    }

    [Serializable]
    public struct SoundCueEntry
    {
        public SoundCueId cueId;
        public AudioClip clip;
        [Range(0f, 1f)] public float defaultVolume;
        [Range(0f, 0.5f)] public float pitchVariation;

        // Multi-clip variants (Footstep x9, Eliminated x4). Empty/absent for single-clip cues.
        public List<AudioClip> clips;

        public AudioMixerChannel mixerChannel;
        public AudioMixerGroup mixerGroup;
    }

    /// <summary>
    /// ScriptableObject database defining audio clip bindings and mixing parameters
    /// for all GDD Section 15 SoundCueId events.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioCueDatabase", menuName = "OpticalShop/Audio Cue Database")]
    public class AudioCueDatabase : ScriptableObject
    {
        [SerializeField] private AudioMixer _defaultMixer;
        [SerializeField] private List<AudioMixerChannelRoute> _channelRoutes = new List<AudioMixerChannelRoute>();
        [SerializeField] private List<SoundCueEntry> _entries = new List<SoundCueEntry>();

        public AudioMixer DefaultMixer => _defaultMixer;
        public IReadOnlyList<AudioMixerChannelRoute> ChannelRoutes => _channelRoutes;
        public IReadOnlyList<SoundCueEntry> Entries => _entries;

        public void SetDefaultMixer(AudioMixer mixer)
        {
            _defaultMixer = mixer;
        }

        public void SetChannelRoutes(List<AudioMixerChannelRoute> routes)
        {
            _channelRoutes = routes ?? new List<AudioMixerChannelRoute>();
        }

        public void SetEntries(List<SoundCueEntry> entries)
        {
            _entries = entries ?? new List<SoundCueEntry>();
        }

        public void AddEntry(
            SoundCueId cueId,
            AudioClip clip,
            float defaultVolume = 1f,
            float pitchVariation = 0f,
            AudioMixerChannel? mixerChannel = null,
            AudioMixerGroup mixerGroup = null)
        {
            _entries.Add(new SoundCueEntry
            {
                cueId = cueId,
                clip = clip,
                defaultVolume = Mathf.Clamp01(defaultVolume),
                pitchVariation = Mathf.Clamp(pitchVariation, 0f, 0.5f),
                mixerChannel = mixerChannel ?? AudioMixerChannelPaths.GetDefaultChannelForCue(cueId),
                mixerGroup = mixerGroup
            });
        }

        public AudioMixerGroup ResolveMixerGroup(SoundCueEntry entry)
        {
            if (entry.mixerGroup != null)
            {
                return entry.mixerGroup;
            }

            if (_channelRoutes != null)
            {
                for (int i = 0; i < _channelRoutes.Count; i++)
                {
                    if (_channelRoutes[i].channel == entry.mixerChannel && _channelRoutes[i].mixerGroup != null)
                    {
                        return _channelRoutes[i].mixerGroup;
                    }
                }
            }

            if (_defaultMixer != null)
            {
                string path = AudioMixerChannelPaths.GetPath(entry.mixerChannel);
                var matches = _defaultMixer.FindMatchingGroups(path);
                if (matches != null && matches.Length > 0)
                {
                    return matches[0];
                }
            }

            return null;
        }

        public void PopulateAdapter(UnityAudioAdapter adapter)
        {
            if (adapter == null || _entries == null) return;

            foreach (var entry in _entries)
            {
                var resolvedGroup = ResolveMixerGroup(entry);
                if (entry.clips != null && entry.clips.Count > 0)
                {
                    adapter.RegisterClips(entry.cueId, entry.clips.ToArray(), entry.defaultVolume, entry.pitchVariation, resolvedGroup);
                }
                else
                {
                    adapter.RegisterClip(entry.cueId, entry.clip, entry.defaultVolume, entry.pitchVariation, resolvedGroup);
                }
            }
        }
    }
}
