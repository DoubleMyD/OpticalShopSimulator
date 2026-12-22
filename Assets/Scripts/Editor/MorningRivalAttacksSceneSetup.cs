using Blocks.Gameplay.Stations.DoorSign;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Rival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpticalShop.Editor
{
    /// <summary>
    /// Editor-only scene authoring utility for RIV-001 (3D Morning Rival Attacks).
    /// Creates and wires /MorningRivalAttacks (Sponge &amp; Bucket, 4 Graffiti Decals, Sidewalk Promoter)
    /// and enables _enableLiveIncomingRivalAttacks on /GameManager using Unity Editor APIs (no raw YAML edits).
    /// </summary>
    public static class MorningRivalAttacksSceneSetup
    {
        private const string MenuPath = "Tools/OpticalShop/Setup/Create Morning Rival Attacks Hierarchy in Active Scene";
        private const string MaterialsFolder = "Assets/Materials/RivalAttacks";

        [MenuItem(MenuPath, false, 100)]
        public static void CreateOrUpdateHierarchyInActiveScene()
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[MorningRivalAttacksSceneSetup] No active loaded scene.");
                return;
            }

            EnsureFolder("Assets/Materials", "RivalAttacks");

            var bucketMat = GetOrCreateMaterial("Mat_CleaningBucket.mat", new Color(0.18f, 0.48f, 0.78f, 1f));
            var spongeMat = GetOrCreateMaterial("Mat_CleaningSponge.mat", new Color(0.95f, 0.84f, 0.20f, 1f));
            var highlightMat = GetOrCreateMaterial("Mat_SpongeHighlightRing.mat", new Color(0.98f, 0.65f, 0.12f, 1f));
            var graffitiMat = GetOrCreateMaterial("Mat_GraffitiDecal.mat", new Color(0.92f, 0.22f, 0.42f, 1f));
            var promoterBodyMat = GetOrCreateMaterial("Mat_PromoterSuit.mat", new Color(0.12f, 0.18f, 0.34f, 1f));
            var promoterSignMat = GetOrCreateMaterial("Mat_PromoterSign.mat", new Color(0.92f, 0.30f, 0.14f, 1f));

            // Remove any prior generated root cleanly via Undo so re-running is idempotent
            var existingRoot = GameObject.Find("MorningRivalAttacks");
            if (existingRoot != null)
            {
                Undo.DestroyObjectImmediate(existingRoot);
            }

            // Compute storefront reference coordinates from existing DoorSign / ExteriorQueuePoint
            var doorSign = Object.FindAnyObjectByType<DoorSignStation>(FindObjectsInactive.Include);
            Vector3 doorPos = doorSign != null ? doorSign.transform.position : new Vector3(0f, 1.4f, -4.5f);
            Vector3 doorForward = doorSign != null ? doorSign.transform.forward : Vector3.forward;
            doorForward.y = 0f;
            if (doorForward.sqrMagnitude < 0.001f) doorForward = Vector3.forward;
            doorForward.Normalize();
            Vector3 doorRight = Vector3.Cross(Vector3.up, doorForward).normalized;

            Vector3 floorAnchor = new Vector3(doorPos.x, 0f, doorPos.z);

            var rootGo = new GameObject("MorningRivalAttacks");
            Undo.RegisterCreatedObjectUndo(rootGo, "Create MorningRivalAttacks Hierarchy");
            rootGo.transform.position = Vector3.zero;
            var controller = Undo.AddComponent<MorningRivalAttackController>(rootGo);

            // 1. Sponge & Bucket Station beside the front door
            var bucketGo = new GameObject("SpongeBucketStation");
            bucketGo.transform.SetParent(rootGo.transform, false);
            bucketGo.transform.position = floorAnchor + doorRight * 1.25f + doorForward * 0.45f;
            var bucketCol = bucketGo.AddComponent<BoxCollider>();
            bucketCol.size = new Vector3(0.42f, 0.45f, 0.42f);
            bucketCol.center = new Vector3(0f, 0.225f, 0f);
            var bucketStation = bucketGo.AddComponent<SpongeBucketStation>();

            var bucketMesh = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bucketMesh.name = "BucketMesh";
            Object.DestroyImmediate(bucketMesh.GetComponent<Collider>());
            bucketMesh.transform.SetParent(bucketGo.transform, false);
            bucketMesh.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            bucketMesh.transform.localScale = new Vector3(0.32f, 0.18f, 0.32f);
            bucketMesh.GetComponent<Renderer>().sharedMaterial = bucketMat;

            var highlightRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            highlightRing.name = "GraffitiAlertRing";
            Object.DestroyImmediate(highlightRing.GetComponent<Collider>());
            highlightRing.transform.SetParent(bucketGo.transform, false);
            highlightRing.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            highlightRing.transform.localScale = new Vector3(0.46f, 0.015f, 0.46f);
            highlightRing.GetComponent<Renderer>().sharedMaterial = highlightMat;
            highlightRing.SetActive(false);

            var spongeRestAnchor = new GameObject("SpongeRestAnchor").transform;
            spongeRestAnchor.SetParent(bucketGo.transform, false);
            spongeRestAnchor.localPosition = new Vector3(0f, 0.39f, 0f);
            spongeRestAnchor.localRotation = Quaternion.identity;

            var spongeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            spongeGo.name = "CleaningSponge";
            spongeGo.transform.SetParent(bucketGo.transform, false);
            spongeGo.transform.position = spongeRestAnchor.position;
            spongeGo.transform.localScale = new Vector3(0.18f, 0.08f, 0.12f);
            spongeGo.GetComponent<Renderer>().sharedMaterial = spongeMat;
            var spongeRb = spongeGo.AddComponent<Rigidbody>();
            spongeRb.mass = 0.25f;
            spongeRb.isKinematic = true;
            spongeRb.useGravity = false;
            var spongeTool = spongeGo.AddComponent<CleaningSpongeTool>();
            AssignPrivateField(spongeTool, "_bucketRestAnchor", spongeRestAnchor);
            AssignPrivateField(bucketStation, "_spongeTool", spongeTool);
            AssignPrivateField(bucketStation, "_spongeRestAnchor", spongeRestAnchor);
            AssignPrivateField(bucketStation, "_highlightVisual", highlightRing);

            // 2. Four Exterior Graffiti Decals across the storefront windows/wall
            var decalsParent = new GameObject("GraffitiDecals");
            decalsParent.transform.SetParent(rootGo.transform, false);
            var decalTargets = new GraffitiDecalTarget[4];
            Vector3[] decalOffsets =
            {
                doorRight * -2.2f + Vector3.up * 1.55f + doorForward * 0.25f,
                doorRight * -1.1f + Vector3.up * 1.25f + doorForward * 0.25f,
                doorRight * 1.4f + Vector3.up * 1.60f + doorForward * 0.25f,
                doorRight * 2.4f + Vector3.up * 1.30f + doorForward * 0.25f
            };

            Quaternion decalRot = Quaternion.LookRotation(-doorForward, Vector3.up);
            for (int i = 0; i < decalOffsets.Length; i++)
            {
                var decalGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                decalGo.name = $"GraffitiDecal_{i + 1}";
                Object.DestroyImmediate(decalGo.GetComponent<Collider>());
                decalGo.transform.SetParent(decalsParent.transform, false);
                decalGo.transform.position = floorAnchor + decalOffsets[i];
                decalGo.transform.rotation = decalRot;
                decalGo.transform.localScale = new Vector3(0.85f, 0.65f, 1f);

                var renderer = decalGo.GetComponent<Renderer>();
                renderer.sharedMaterial = graffitiMat;
                renderer.enabled = false;

                var boxCol = decalGo.AddComponent<BoxCollider>();
                boxCol.size = new Vector3(1f, 1f, 0.14f);
                boxCol.enabled = false;

                var decalTarget = decalGo.AddComponent<GraffitiDecalTarget>();
                AssignPrivateField(decalTarget, "_decalIndex", i);
                AssignPrivateField(decalTarget, "_decalRenderer", renderer);
                AssignPrivateField(decalTarget, "_interactionCollider", boxCol);
                decalTargets[i] = decalTarget;
            }

            // 3. Sidewalk Promoter NPC standing clear of the shop entrance / NavMesh customer path
            var promoterGo = new GameObject("SidewalkPromoter");
            promoterGo.transform.SetParent(rootGo.transform, false);
            promoterGo.transform.position = floorAnchor + doorRight * -3.0f + doorForward * 2.2f;
            promoterGo.transform.rotation = Quaternion.LookRotation(-doorForward, Vector3.up);

            var promoterCol = promoterGo.AddComponent<CapsuleCollider>();
            promoterCol.center = new Vector3(0f, 0.95f, 0f);
            promoterCol.radius = 0.35f;
            promoterCol.height = 1.9f;
            promoterCol.enabled = false;

            var promoterVisualRoot = new GameObject("VisualRoot");
            promoterVisualRoot.transform.SetParent(promoterGo.transform, false);

            var bodyMesh = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bodyMesh.name = "BodyMesh";
            Object.DestroyImmediate(bodyMesh.GetComponent<Collider>());
            bodyMesh.transform.SetParent(promoterVisualRoot.transform, false);
            bodyMesh.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            bodyMesh.transform.localScale = new Vector3(0.55f, 0.95f, 0.55f);
            bodyMesh.GetComponent<Renderer>().sharedMaterial = promoterBodyMat;

            var signPivot = new GameObject("SignPivot");
            signPivot.transform.SetParent(promoterVisualRoot.transform, false);
            signPivot.transform.localPosition = new Vector3(0.45f, 1.35f, 0.15f);

            var signMesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            signMesh.name = "LuxOpticSign";
            Object.DestroyImmediate(signMesh.GetComponent<Collider>());
            signMesh.transform.SetParent(signPivot.transform, false);
            signMesh.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            signMesh.transform.localScale = new Vector3(0.75f, 0.45f, 0.06f);
            signMesh.GetComponent<Renderer>().sharedMaterial = promoterSignMat;

            promoterVisualRoot.SetActive(false);

            var promoterController = promoterGo.AddComponent<SidewalkPromoterController>();
            AssignPrivateField(promoterController, "_visualRoot", promoterVisualRoot);
            AssignPrivateField(promoterController, "_interactionCollider", promoterCol);
            AssignPrivateField(promoterController, "_signPropTransform", signPivot.transform);

            // Wire MorningRivalAttackController serialized references
            var controllerSo = new SerializedObject(controller);
            var decalsProp = controllerSo.FindProperty("_graffitiDecals");
            decalsProp.arraySize = decalTargets.Length;
            for (int i = 0; i < decalTargets.Length; i++)
            {
                decalsProp.GetArrayElementAtIndex(i).objectReferenceValue = decalTargets[i];
            }
            controllerSo.FindProperty("_cleaningSponge").objectReferenceValue = spongeTool;
            controllerSo.FindProperty("_spongeBucket").objectReferenceValue = bucketStation;
            controllerSo.FindProperty("_sidewalkPromoter").objectReferenceValue = promoterController;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            // Wire GameCompositionRoot on /GameManager and enable live incoming rival attacks
            var gcr = Object.FindAnyObjectByType<GameCompositionRoot>(FindObjectsInactive.Include);
            if (gcr != null)
            {
                Undo.RecordObject(gcr, "Wire MorningRivalAttackController on GameCompositionRoot");
                var gcrSo = new SerializedObject(gcr);
                gcrSo.FindProperty("_enableLiveIncomingRivalAttacks").boolValue = true;
                gcrSo.FindProperty("_morningRivalAttackController").objectReferenceValue = controller;
                gcrSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(gcr);
            }
            else
            {
                Debug.LogWarning("[MorningRivalAttacksSceneSetup] GameCompositionRoot not found in active scene.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = rootGo;
            Debug.Log("[MorningRivalAttacksSceneSetup] Created /MorningRivalAttacks and enabled _enableLiveIncomingRivalAttacks = true on GameCompositionRoot. Adjust 3D positions in Scene View and save OpticalShop.unity (Ctrl+S).");
        }

        private static void EnsureFolder(string parent, string childName)
        {
            if (!AssetDatabase.IsValidFolder(parent))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            string full = $"{parent}/{childName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, childName);
            }
        }

        private static Material GetOrCreateMaterial(string fileName, Color color)
        {
            string path = $"{MaterialsFolder}/{fileName}";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
                return existing;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);

            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void AssignPrivateField(Object target, string fieldName, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AssignPrivateField(Object target, string fieldName, int value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(fieldName);
            if (prop != null)
            {
                prop.intValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
