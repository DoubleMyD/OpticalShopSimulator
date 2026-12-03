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

            void AddEntry(SoundCueId id, string soundDefOrClipPath, float volume = 1f, float pitchVar = 0f)
            {
                AudioClip clip = null;
                if (soundDefOrClipPath.EndsWith(".asset", StringComparison.OrdinalIgnoreCase))
                {
                    var def = AssetDatabase.LoadAssetAtPath<SoundDef>(soundDefOrClipPath);
                    if (def != null && def.clips != null && def.clips.Count > 0)
                    {
                        clip = def.clips[0];
                    }
                }
                else
                {
                    clip = AssetDatabase.LoadAssetAtPath<AudioClip>(soundDefOrClipPath);
                }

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

            // Populate all 17 GDD Section 15 cues with accurate paths under Assets/Audio/Sounddefs/Stations/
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
