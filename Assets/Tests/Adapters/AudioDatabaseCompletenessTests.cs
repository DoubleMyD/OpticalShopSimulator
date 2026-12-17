using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Audio;
using OpticalShop.Application.Ports;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace OpticalShop.Adapters.Tests
{
    [TestFixture]
    public class AudioDatabaseCompletenessTests
    {
        private static readonly string[] GddSection15CueNames =
        {
            "OccluderSlide",
            "TrialLensInsert",
            "AxisDialDetent",
            "FocusPerfectTone",
            "CutterHeadSnap",
            "CutterHumOptimal",
            "CutterScreechWorn",
            "CutterShatter",
            "RepairScrewDriver",
            "RepairBendCreak",
            "RepairPartSnap",
            "RepairSlip",
            "RepairComplete",
            "DoorBellChime",
            "ImpulsePick",
            "CashDrop",
            "CashDrawerKaChing",
            "CoinPick",
            "BillPick",
            "POSBeep",
            "ReceiptPrint",
            "SecurityWhistle",
            "SignFlip",
            "ClosingBell",
            "GraffitiScrub",
            "SabotageSpray",
            "SabotageGlue",
            "SabotageLabelSwap",
            "LevelUp",
            "CustomerWalkout"
        };

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Given_SoundCueIdEnum_When_CheckedAgainstGddSection15_Then_All30RequiredCuesPresent()
        {
            Assert.AreEqual(30, GddSection15CueNames.Length);

            var gddIntValues = new HashSet<int>();
            foreach (string cueName in GddSection15CueNames)
            {
                Assert.IsTrue(
                    Enum.TryParse<SoundCueId>(cueName, ignoreCase: false, out var parsed),
                    $"Missing Master GDD §15 cue in SoundCueId: {cueName}");
                Assert.IsTrue(
                    gddIntValues.Add((int)parsed),
                    $"Duplicate integer value {(int)parsed} for GDD cue {cueName}");
            }

            // Pre-existing serialized indices (0..21) must remain strictly intact.
            Assert.AreEqual(0, (int)SoundCueId.TrialLensInsert);
            Assert.AreEqual(1, (int)SoundCueId.AxisDialDetent);
            Assert.AreEqual(2, (int)SoundCueId.FocusPerfectTone);
            Assert.AreEqual(3, (int)SoundCueId.CutterHeadSnap);
            Assert.AreEqual(4, (int)SoundCueId.CutterHumOptimal);
            Assert.AreEqual(5, (int)SoundCueId.CutterScreechWorn);
            Assert.AreEqual(6, (int)SoundCueId.CutterShatter);
            Assert.AreEqual(7, (int)SoundCueId.DoorBellChime);
            Assert.AreEqual(8, (int)SoundCueId.CashDrawerKaChing);
            Assert.AreEqual(9, (int)SoundCueId.CoinPick);
            Assert.AreEqual(10, (int)SoundCueId.BillPick);
            Assert.AreEqual(11, (int)SoundCueId.POSBeep);
            Assert.AreEqual(12, (int)SoundCueId.ReceiptPrint);
            Assert.AreEqual(13, (int)SoundCueId.SabotageSuccess);
            Assert.AreEqual(14, (int)SoundCueId.PatrolWhistle);
            Assert.AreEqual(15, (int)SoundCueId.GraffitiSpray);
            Assert.AreEqual(16, (int)SoundCueId.BouncerLeave);
            Assert.AreEqual(17, (int)SoundCueId.ExamCompletedChime);
            Assert.AreEqual(18, (int)SoundCueId.SleepSnore);
            Assert.AreEqual(19, (int)SoundCueId.Footstep);
            Assert.AreEqual(20, (int)SoundCueId.Eliminated);
            Assert.AreEqual(21, (int)SoundCueId.ClosingBell);
        }

        [Test]
        public void Given_UnmappedOrNullClipCue_When_PlayCueCalled_Then_DoesNotThrow()
        {
            var hostGo = new GameObject("AudioAdapterNullCueTestHost");
            _createdObjects.Add(hostGo);
            var audioSource = hostGo.AddComponent<AudioSource>();

            var followGo = new GameObject("AudioAdapterNullCueFollow");
            _createdObjects.Add(followGo);

            var adapters = new[]
            {
                new UnityAudioAdapter(null),
                new UnityAudioAdapter(audioSource)
            };

            foreach (var adapter in adapters)
            {
                adapter.RegisterClip(SoundCueId.RepairSlip, null, 1f, 0.05f, null);
                adapter.RegisterClips(SoundCueId.RepairComplete, new AudioClip[] { null, null }, 1f, 0f, null);

                Assert.DoesNotThrow(() => adapter.PlayCue(SoundCueId.OccluderSlide));
                Assert.DoesNotThrow(() => adapter.PlayCue((SoundCueId)9999, 0.5f));
                Assert.DoesNotThrow(() => adapter.PlayCue(SoundCueId.RepairSlip, 0.75f));
                Assert.DoesNotThrow(() => adapter.PlayCue(SoundCueId.RepairComplete, 1f, Vector3.zero, null));
                Assert.DoesNotThrow(() => adapter.PlayCue(SoundCueId.RepairSlip, 1f, null, followGo.transform));
                Assert.DoesNotThrow(() => adapter.StopCue(SoundCueId.OccluderSlide));
                Assert.DoesNotThrow(() => adapter.StopCue(SoundCueId.RepairSlip));
            }
        }

        [Test]
        public void Given_AudioCueEntryWithMixerGroup_When_Played_Then_RoutesThroughAssignedMixerGroup()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/Mixers/DefaultMixer.mixer");
            Assert.IsNotNull(mixer, "Expected DefaultMixer.mixer at Assets/Audio/Mixers/DefaultMixer.mixer");

            var allGroups = mixer.FindMatchingGroups(string.Empty);
            AudioMixerGroup sfxGroup = Array.Find(allGroups, g => g.name == "SFX");
            AudioMixerGroup menusGroup = Array.Find(allGroups, g => g.name == "Menus");
            AudioMixerGroup footstepsGroup = Array.Find(allGroups, g => g.name == "Footsteps");
            Assert.IsNotNull(sfxGroup);
            Assert.IsNotNull(menusGroup);
            Assert.IsNotNull(footstepsGroup);

            var testClip = AudioClip.Create("TestAudioTone", 441, 1, 44100, false);
            _createdObjects.Add(testClip);

            var sourceGo = new GameObject("AudioAdapterRoutingTestHost");
            _createdObjects.Add(sourceGo);
            var audioSource = sourceGo.AddComponent<AudioSource>();

            var followGo = new GameObject("AudioAdapterRoutingFollow");
            _createdObjects.Add(followGo);

            var db = ScriptableObject.CreateInstance<AudioCueDatabase>();
            _createdObjects.Add(db);
            db.SetDefaultMixer(mixer);
            db.SetChannelRoutes(new List<AudioMixerChannelRoute>
            {
                new AudioMixerChannelRoute
                {
                    channel = AudioMixerChannel.SfxUi,
                    gddChannelPath = AudioMixerChannelPaths.GetPath(AudioMixerChannel.SfxUi),
                    mixerGroup = menusGroup
                },
                new AudioMixerChannelRoute
                {
                    channel = AudioMixerChannel.SfxFootsteps,
                    gddChannelPath = AudioMixerChannelPaths.GetPath(AudioMixerChannel.SfxFootsteps),
                    mixerGroup = footstepsGroup
                }
            });

            // 1. Direct entry mixerGroup override
            db.AddEntry(
                SoundCueId.TrialLensInsert,
                testClip,
                1f,
                0f,
                AudioMixerChannel.SfxStationsSnellen,
                sfxGroup);

            // 2. Channel-route fallback (entry.mixerGroup == null)
            db.AddEntry(
                SoundCueId.LevelUp,
                testClip,
                1f,
                0f,
                AudioMixerChannel.SfxUi,
                null);

            // 3. Follow-attached routing
            db.AddEntry(
                SoundCueId.Footstep,
                testClip,
                1f,
                0f,
                AudioMixerChannel.SfxFootsteps,
                footstepsGroup);

            var adapter = new UnityAudioAdapter(audioSource);
            db.PopulateAdapter(adapter);

            adapter.PlayCue(SoundCueId.TrialLensInsert, 1f);
            Assert.AreSame(sfxGroup, audioSource.outputAudioMixerGroup);

            adapter.PlayCue(SoundCueId.LevelUp, 1f);
            Assert.AreSame(menusGroup, audioSource.outputAudioMixerGroup);

            adapter.PlayCue(SoundCueId.Footstep, 1f, null, followGo.transform);
            var followSource = followGo.GetComponentInChildren<AudioSource>();
            Assert.IsNotNull(followSource, "Expected follow AudioSource to be created on target transform.");
            Assert.AreSame(footstepsGroup, followSource.outputAudioMixerGroup);

            adapter.StopCue(SoundCueId.Footstep);
            Assert.AreEqual(0, followGo.GetComponentsInChildren<AudioSource>().Length);
        }

        [Test]
        public void Given_AudioCueDatabaseAsset_When_Validated_Then_LoadsCleanlyHasAll30GddCuesNoDuplicateIdsOrClipsAndWiresMixerGroups()
        {
            var db = AssetDatabase.LoadAssetAtPath<AudioCueDatabase>("Assets/Audio/AudioCueDatabase.asset");
            Assert.IsNotNull(db, "AudioCueDatabase.asset failed to load.");
            Assert.IsNotNull(db.DefaultMixer, "AudioCueDatabase.asset should reference DefaultMixer.");

            string[] requiredGddChannels =
            {
                "SFX_Stations/Snellen",
                "SFX_Stations/Cutter",
                "SFX_Stations/Repair",
                "SFX_Stations/CashRegister",
                "SFX_Stations/Maintenance",
                "SFX_Ambience",
                "SFX_Ambience/Exterior",
                "SFX_UI"
            };

            var routeByPath = new Dictionary<string, AudioMixerGroup>();
            foreach (var route in db.ChannelRoutes)
            {
                if (!string.IsNullOrEmpty(route.gddChannelPath))
                {
                    routeByPath[route.gddChannelPath] = route.mixerGroup;
                }
            }

            foreach (string gddChannel in requiredGddChannels)
            {
                Assert.IsTrue(routeByPath.ContainsKey(gddChannel), $"Missing channel route for {gddChannel}");
                Assert.IsNotNull(routeByPath[gddChannel], $"Channel route {gddChannel} must resolve a non-null AudioMixerGroup.");
            }

            var seenCueIds = new HashSet<SoundCueId>();
            var seenClipAssets = new HashSet<AudioClip>();

            foreach (var entry in db.Entries)
            {
                Assert.IsTrue(
                    seenCueIds.Add(entry.cueId),
                    $"Duplicate SoundCueId entry found in AudioCueDatabase.asset: {entry.cueId}");

                Assert.AreEqual(
                    AudioMixerChannelPaths.GetDefaultChannelForCue(entry.cueId),
                    entry.mixerChannel,
                    $"Unexpected mixerChannel on {entry.cueId}");

                var resolvedGroup = db.ResolveMixerGroup(entry);
                Assert.IsNotNull(resolvedGroup, $"Entry {entry.cueId} must resolve a non-null AudioMixerGroup.");

                if (entry.clips != null && entry.clips.Count > 0)
                {
                    Assert.IsNull(
                        entry.clip,
                        $"Multi-clip entry {entry.cueId} should keep single clip field null to avoid duplication.");

                    var seenInEntry = new HashSet<AudioClip>();
                    foreach (var variantClip in entry.clips)
                    {
                        Assert.IsNotNull(variantClip, $"Null clip element inside clips list for {entry.cueId}");
                        Assert.IsTrue(
                            seenInEntry.Add(variantClip),
                            $"Duplicate clip {variantClip.name} inside clips list for {entry.cueId}");
                        Assert.IsTrue(
                            seenClipAssets.Add(variantClip),
                            $"Duplicate clip binding across entries: {variantClip.name} on {entry.cueId}");
                    }
                }
                else if (entry.clip != null)
                {
                    Assert.IsTrue(
                        seenClipAssets.Add(entry.clip),
                        $"Duplicate clip binding across entries: {entry.clip.name} on {entry.cueId}");
                }
            }

            foreach (string cueName in GddSection15CueNames)
            {
                Assert.IsTrue(Enum.TryParse<SoundCueId>(cueName, out var cueId));
                Assert.IsTrue(
                    seenCueIds.Contains(cueId),
                    $"AudioCueDatabase.asset is missing GDD §15 cue entry: {cueName}");
            }

            Assert.IsTrue(seenCueIds.Contains(SoundCueId.Footstep));
            Assert.IsTrue(seenCueIds.Contains(SoundCueId.Eliminated));
            Assert.IsTrue(seenCueIds.Contains(SoundCueId.ExamCompletedChime));
            Assert.IsTrue(seenCueIds.Contains(SoundCueId.SleepSnore));

            var adapter = new UnityAudioAdapter(null);
            db.PopulateAdapter(adapter);
            foreach (string cueName in GddSection15CueNames)
            {
                Assert.IsTrue(Enum.TryParse<SoundCueId>(cueName, out var cueId));
                Assert.IsTrue(adapter.TryGetRegisteredMixerGroup(cueId, out var registeredGroup));
                Assert.IsNotNull(registeredGroup);
                Assert.DoesNotThrow(() => adapter.PlayCue(cueId));
            }
        }
    }
}
