using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.DayCycleLoop;
using OpticalShop.Adapters.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;

namespace OpticalShop.Editor
{
    public static class TestSceneDayCycleBuilder
    {
        [MenuItem("OpticalShop/Setup Arch-019 Day Cycle Test Scene")]
        public static void BuildDayCycleScene()
        {
            Debug.Log("[TestSceneDayCycleBuilder] Starting Arch-019 Setup...");

            const string testSceneDir = "Assets/Scenes/TestScenes";
            if (!AssetDatabase.IsValidFolder(testSceneDir))
            {
                AssetDatabase.CreateFolder("Assets/Scenes", "TestScenes");
            }

            const string scenePath = "Assets/Scenes/TestScenes/TestScene_DayCycle.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Floor Plane
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(2f, 1f, 2f); // 20x20m

            // 2. SunLight
            var lightGo = new GameObject("SunLight");
            var sunLight = lightGo.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.intensity = 1.0f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // 3. Main Camera with AudioListener & CinemachineBrain
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CinemachineBrain>();
            camGo.transform.position = new Vector3(0f, 1.8f, -5f);

            // 4. Player Prefab & FreeLook Camera
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/CPlayerCapsule.prefab");
            GameObject playerGo = null;
            if (playerPrefab != null)
            {
                playerGo = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
                playerGo.transform.position = new Vector3(0f, 1f, 0f);
                if (!playerGo.CompareTag("Player"))
                {
                    playerGo.tag = "Player";
                }

                var freeLookPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/[BB] FreeLook.prefab");
                if (freeLookPrefab != null)
                {
                    var freeLookGo = (GameObject)PrefabUtility.InstantiatePrefab(freeLookPrefab);
                    var cmCam = freeLookGo.GetComponentInChildren<CinemachineCamera>();
                    var camTarget = playerGo.transform.Find("PlayerCameraRoot");
                    if (cmCam != null && camTarget != null)
                    {
                        cmCam.Follow = camTarget;
                    }
                }
            }
            else
            {
                Debug.LogWarning("[TestSceneDayCycleBuilder] CPlayerCapsule.prefab not found.");
            }

            // 5. Composition Root, CoreDirector & AudioSource
            var compRootGo = new GameObject("[CompositionRoot]");
            var audioSource = compRootGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            var db = AssetDatabase.LoadAssetAtPath<AudioCueDatabase>("Assets/Audio/AudioCueDatabase.asset");
            var compRoot = compRootGo.AddComponent<GameCompositionRoot>();
            var soCompRoot = new SerializedObject(compRoot);
            soCompRoot.FindProperty("_audioSource").objectReferenceValue = audioSource;
            soCompRoot.FindProperty("_audioCueDatabase").objectReferenceValue = db;
            soCompRoot.FindProperty("_logDomainEvents").boolValue = true;
            soCompRoot.ApplyModifiedProperties();

            var coreDirector = compRootGo.AddComponent<CoreDirector>();
            var soDirector = new SerializedObject(coreDirector);
            soDirector.FindProperty("unityAudioMixer").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/Mixers/DefaultMixer.mixer");
            soDirector.FindProperty("soundGameObjectPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Audio/SoundGameObject.prefab");
            soDirector.ApplyModifiedProperties();

            // 5. UI Toolkit HUD
            var uiHudGo = new GameObject("[UI_HUD]");
            var uiDoc = uiHudGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            uiDoc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/UXML/HUD/GameHUD.uxml");
            var hudAdapter = uiHudGo.AddComponent<FpsHudViewAdapter>();

            // 6. DoorSign Interactable
            var doorSignGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            doorSignGo.name = "DoorSign_Interactable";
            doorSignGo.transform.position = new Vector3(2f, 1f, 3f);
            doorSignGo.transform.localScale = new Vector3(0.4f, 0.6f, 0.1f);
            var doorSignRenderer = doorSignGo.GetComponent<Renderer>();
            var doorTrigger = doorSignGo.AddComponent<BoxCollider>();
            doorTrigger.isTrigger = true;
            doorTrigger.size = new Vector3(4f, 3f, 15f); // Comfortable trigger zone
            var doorInteractable = doorSignGo.AddComponent<DayCycleInteractable>();
            doorInteractable.Configure(DayCycleInteractable.InteractionType.DoorSignOpenShop, "Premi [E] per aprire il negozio (Sign OPEN)", hudAdapter);

            // 7. Bed Interactable
            var bedGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bedGo.name = "Bed_Interactable";
            bedGo.transform.position = new Vector3(-4f, 0.5f, 3f);
            bedGo.transform.localScale = new Vector3(2f, 0.6f, 1.2f);
            var bedTrigger = bedGo.AddComponent<BoxCollider>();
            bedTrigger.isTrigger = true;
            bedTrigger.size = new Vector3(1.8f, 3f, 2.5f);
            var bedInteractable = bedGo.AddComponent<DayCycleInteractable>();
            bedInteractable.Configure(DayCycleInteractable.InteractionType.BedSleepAndAdvanceDay, "Premi [E] per dormire e salvare", hudAdapter);

            // 8. Test Runner
            var testRunnerGo = new GameObject("[DayCycleTestRunner]");
            var testRunner = testRunnerGo.AddComponent<DayCycleTestRunner>();
            testRunner.Configure(sunLight, doorSignRenderer);

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[TestSceneDayCycleBuilder] Successfully created and saved {scenePath}");
        }
    }
}
