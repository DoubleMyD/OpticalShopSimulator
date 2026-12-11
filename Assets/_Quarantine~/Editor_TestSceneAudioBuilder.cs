using System;
using System.Collections.Generic;
using System.IO;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

namespace OpticalShop.Editor
{
    public static class TestSceneAudioBuilder
    {
        [MenuItem("OpticalShop/Setup Arch-018 Audio Database and Scene")]
        public static void BuildAudioCueDatabaseAndScene()
        {
            Debug.Log("[TestSceneAudioBuilder] Starting Arch-018 Setup...");

            // 1. Create or load AudioCueDatabase
            const string dbPath = "Assets/Audio/AudioCueDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<AudioCueDatabase>(dbPath);
            if (db == null)
            {
                db = ScriptableObject.CreateInstance<AudioCueDatabase>();
                AssetDatabase.CreateAsset(db, dbPath);
                Debug.Log($"[TestSceneAudioBuilder] Created new AudioCueDatabase asset at {dbPath}");
            }

            var entries = new List<SoundCueEntry>();

            AudioClip ResolveClip(string soundDefOrClipPath)
            {
                if (soundDefOrClipPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                {
                    var def = AssetDatabase.LoadAssetAtPath<SoundDef>(soundDefOrClipPath);
                    if (def != null && def.clips != null && def.clips.Count > 0)
                    {
                        return def.clips[0];
                    }

                    return null;
                }

                return AssetDatabase.LoadAssetAtPath<AudioClip>(soundDefOrClipPath);
            }

            void AddEntry(SoundCueId id, string soundDefOrClipPath, float volume = 1f, float pitchVar = 0f)
            {
                AudioClip clip = ResolveClip(soundDefOrClipPath);

                if (clip == null)
                {
                    Debug.LogWarning($"[TestSceneAudioBuilder] Clip not found for {id} at {soundDefOrClipPath}");
                }
                else
                {
                    Debug.Log($"[TestSceneAudioBuilder] Bound {id} -> {clip.name}");
                }

                entries.Add(new SoundCueEntry
                {
                    cueId = id,
                    clip = clip,
                    defaultVolume = volume,
                    pitchVariation = pitchVar
                });
            }

            void AddListEntry(SoundCueId id, string soundDefPath, float volume = 1f, float pitchVar = 0f)
            {
                var def = AssetDatabase.LoadAssetAtPath<SoundDef>(soundDefPath);
                var clips = def != null && def.clips != null && def.clips.Count > 0
                    ? new List<AudioClip>(def.clips)
                    : new List<AudioClip>();

                if (clips.Count == 0)
                {
                    Debug.LogWarning($"[TestSceneAudioBuilder] No clips in {soundDefPath} for {id}");
                }
                else
                {
                    Debug.Log($"[TestSceneAudioBuilder] Bound {id} -> {clips.Count} clips from {soundDefPath}");
                }

                entries.Add(new SoundCueEntry
                {
                    cueId = id,
                    clip = clips.Count > 0 ? clips[0] : null,
                    clips = clips,
                    defaultVolume = volume,
                    pitchVariation = pitchVar
                });
            }

            // Populate all 21 GDD Section 15 cues (17 existing + ExamCompletedChime + SleepSnore +
            // Footstep/Eliminated clip-list rows from 01 Q6) under Assets/Audio/Sounddefs/
            AddEntry(SoundCueId.DoorBellChime, "Assets/Audio/Sounddefs/Utility/SoundDef_FlipSign.asset", 1.0f, 0.05f);
            AddEntry(SoundCueId.TrialLensInsert, "Assets/Audio/Sounddefs/Stations/SnellenTest/SoundDef_StepConfirm.asset", 0.9f, 0.05f);
            AddEntry(SoundCueId.AxisDialDetent, "Assets/Audio/Sounddefs/Stations/SnellenTest/SoundDef_DetentClick.asset", 0.8f, 0.05f);
            AddEntry(SoundCueId.FocusPerfectTone, "Assets/Audio/Sounddefs/Stations/SnellenTest/SoundDef_ExamComplete.asset", 1.0f, 0.0f);
            AddEntry(SoundCueId.CutterHeadSnap, "Assets/Audio/Sounddefs/Stations/LensCutter/SoundDef_AssemblyComplete.asset", 1.0f, 0.0f);
            AddEntry(SoundCueId.CutterHumOptimal, "Assets/Audio/Sounddefs/Stations/LensCutter/SoundDef_CutStart.asset", 1.0f, 0.0f);
            AddEntry(SoundCueId.CutterScreechWorn, "Assets/Audio/Sounddefs/Stations/SnellenTest/SoundDef_PatientAngry.asset", 1.0f, 0.05f);
            AddEntry(SoundCueId.CutterShatter, "Assets/Audio/Sounddefs/Stations/LensCutter/SoundDef_Shatter.asset", 1.0f, 0.1f);
            AddEntry(SoundCueId.CashDrawerKaChing, "Assets/Audio/Clips/UI and HUD/CountdownBeep.wav", 1.0f, 0.0f);
            AddEntry(SoundCueId.CoinPick, "Assets/Audio/Sounddefs/Stations/DeskStation/SoundDef_CorrectItemPlacedInBowl.asset", 0.9f, 0.05f);
            AddEntry(SoundCueId.BillPick, "Assets/Audio/Sounddefs/Stations/DeskStation/SoundDef_WrongItemPlacedInBowl.asset", 0.9f, 0.05f);
            AddEntry(SoundCueId.POSBeep, "Assets/Audio/Clips/UI and HUD/CountdownBeep.wav", 0.8f, 0.0f);
            AddEntry(SoundCueId.ReceiptPrint, "Assets/Audio/Sounddefs/Utility/SoundDef_FlipSign.asset", 0.8f, 0.05f);
            AddEntry(SoundCueId.SabotageSuccess, "Assets/Audio/Sounddefs/Stations/DeskStation/SoundDef_CustomerLeavesSatisfied.asset", 1.0f, 0.0f);
            AddEntry(SoundCueId.PatrolWhistle, "Assets/Audio/Clips/UI and HUD/CountdownBeep.wav", 1.0f, 0.0f);
            AddEntry(SoundCueId.GraffitiSpray, "Assets/Audio/Sounddefs/Stations/SnellenTest/SoundDef_ExamCancel.asset", 1.0f, 0.05f);
            AddEntry(SoundCueId.BouncerLeave, "Assets/Audio/Sounddefs/Stations/DeskStation/SoundDef_CustomerLeavesUnsatisfied.asset", 1.0f, 0.0f);
            AddEntry(SoundCueId.ExamCompletedChime, "Assets/Audio/Sounddefs/Stations/SnellenTest/SoundDef_ExamComplete.asset", 1.0f, 0.0f);
            // SleepSnore default: OfficeBedStation null-SoundDef site (01 Q8). No dedicated clip asset exists —
            // placeholder footstep clip reused as the default until content work lands.
            AddEntry(SoundCueId.SleepSnore, "Assets/Audio/Clips/Player/Footsteps And Landing/Player_Footstep_01.wav", 0.8f, 0.05f);
            // Multi-clip cue rows (01 Q6): adapter picks random-not-last per playback.
            // These cues have no SoundCueId in the original 17-value enum — they are migrated
            // SoundDefs (footstep/eliminated) whose clip lists land here as data, per 01 Q6.
            AddListEntry(SoundCueId.Footstep, "Assets/Audio/Sounddefs/Default/SoundDef_Footstep.asset", 1.0f, 0.05f);
            AddListEntry(SoundCueId.Eliminated, "Assets/Audio/Sounddefs/Default/SoundDef_Eliminated.asset", 1.0f, 0.05f);

            db.SetEntries(entries);
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TestSceneAudioBuilder] Saved AudioCueDatabase with {entries.Count} entries.");

            // 2. Setup Test Scene
            const string testSceneDir = "Assets/Scenes/TestScenes";
            if (!AssetDatabase.IsValidFolder(testSceneDir))
            {
                AssetDatabase.CreateFolder("Assets/Scenes", "TestScenes");
            }

            const string scenePath = "Assets/Scenes/TestScenes/TestScene_Audio.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);

            // Clean existing root objects to ensure fresh setup
            var rootObjects = scene.GetRootGameObjects();
            foreach (var go in rootObjects)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }

            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0, 1.5f, -5f);
            camGo.transform.rotation = Quaternion.Euler(10f, 0f, 0f);

            // Directional Light
            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.0f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Audio Root
            var audioRootGo = new GameObject("[AudioRoot]");
            var audioSource = audioRootGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/Mixers/DefaultMixer.mixer");
            if (mixer != null)
            {
                var sfxGroups = mixer.FindMatchingGroups("SFX");
                if (sfxGroups != null && sfxGroups.Length > 0)
                {
                    audioSource.outputAudioMixerGroup = sfxGroups[0];
                    Debug.Log($"[TestSceneAudioBuilder] Routed AudioSource to SFX group: {sfxGroups[0].name}");
                }
            }

            // Composition Root
            var compRootGo = new GameObject("[CompositionRoot]");
            var compRoot = compRootGo.AddComponent<GameCompositionRoot>();
            var soCompRoot = new SerializedObject(compRoot);
            soCompRoot.FindProperty("_audioSource").objectReferenceValue = audioSource;
            soCompRoot.FindProperty("_audioCueDatabase").objectReferenceValue = db;
            soCompRoot.FindProperty("_logDomainEvents").boolValue = true;
            soCompRoot.ApplyModifiedProperties();

            // Test Runner
            var testRunnerGo = new GameObject("[AudioTestRunner]");
            testRunnerGo.AddComponent<AudioTestRunner>();

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TestSceneAudioBuilder] Successfully saved populated test scene at {scenePath}");
        }
    }
}
