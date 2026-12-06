// TestScene_Customers.unity setup (Arch-024) — eval_file method-body form.
// Clean-architecture customer test scene: NavMesh floor + waypoints + composition root + rig.
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);

// --- Ground plane with NavMeshSurface (baked for agent navigation) ---
var ground = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
ground.name = "NavMeshFloor";
ground.transform.localScale = new UnityEngine.Vector3(3f, 1f, 3f);
var surfType = System.Type.GetType("Unity.AI.Navigation.NavMeshSurface, Unity.AI.Navigation");
if (surfType != null)
{
    var surf = ground.AddComponent(surfType);
    var buildMethod = surfType.GetMethod("BuildNavMesh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
    if (buildMethod != null) buildMethod.Invoke(surf, null);
    UnityEngine.Debug.Log("[setup] NavMeshSurface added + baked: " + (buildMethod != null));
}
else
{
    UnityEngine.Debug.LogWarning("[setup] NavMeshSurface type not found — agent navigation unavailable.");
}

// --- Waypoint anchors (empty transforms at ticket-specified positions) ---
var anchorsRoot = new UnityEngine.GameObject("Waypoints");
string[] names = new string[] { "SpawnPoint", "FrontDeskTarget", "WaitingChairTarget", "ExitTarget" };
float[] x = new float[] { 0f, 0f, 4f, 0f };
float[] z = new float[] { -8f, 0f, 2f, -10f };
for (int i = 0; i < names.Length; i++)
{
    var wp = new UnityEngine.GameObject(names[i]);
    wp.transform.SetParent(anchorsRoot.transform, false);
    wp.transform.position = new UnityEngine.Vector3(x[i], 0f, z[i]);
}

// --- Core_Director: composition root + audio cue database ---
var coreGo = new UnityEngine.GameObject("Core_Director");
var compRoot = coreGo.AddComponent<OpticalShop.Adapters.Composition.GameCompositionRoot>();
var audioDb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Audio/AudioCueDatabase.asset");
var dbField = typeof(OpticalShop.Adapters.Composition.GameCompositionRoot).GetField("_audioCueDatabase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
if (dbField != null) dbField.SetValue(compRoot, audioDb);
UnityEditor.EditorUtility.SetDirty(compRoot);

// --- Customer rig prefab: load and place at spawn for live inspection ---
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/Customers/Ccasual_Female_K.prefab");
if (prefab != null)
{
    var spawnWp = UnityEngine.GameObject.Find("Waypoints/SpawnPoint");
    var rig = UnityEngine.Object.Instantiate(prefab, spawnWp.transform.position, UnityEngine.Quaternion.identity);
    rig.name = "CustomerRig";

    // Strip legacy Blocks.Gameplay comps (patience/FSM/visuals/billboard) — they fire unconfigured in this scene and spam errors; test targets clean-arch stack only.
    foreach (var c in rig.GetComponents<UnityEngine.MonoBehaviour>())
    {
        var ns = c.GetType().Namespace;
        if (ns != null && ns.StartsWith("Blocks.Gameplay"))
            UnityEngine.Object.DestroyImmediate(c);
    }

    // Ensure NavMeshAgent speed/stopping distance per ticket
    var agent = rig.GetComponent<UnityEngine.AI.NavMeshAgent>();
    if (agent != null) { agent.speed = 1.6f; agent.stoppingDistance = 0.3f; }
    else { UnityEngine.Debug.LogWarning("[setup] Customer prefab has no NavMeshAgent."); }

    // Animator present?
    var anim = rig.GetComponentInChildren<UnityEngine.Animator>();
    UnityEngine.Debug.Log("[setup] Animator present: " + (anim != null));

    // CustomerAnimationAdapter (clean arch presentation adapter)
    var adapterType = System.Type.GetType("OpticalShop.Adapters.Animations.CustomerAnimationAdapter, OpticalShop.Adapters");
    if (adapterType != null)
    {
        var adapter = rig.AddComponent(adapterType);
        var animField = adapterType.GetField("_animator", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (animField != null && anim != null) animField.SetValue(adapter, anim);
        UnityEditor.EditorUtility.SetDirty(adapter);
    }
    else
    {
        UnityEngine.Debug.LogWarning("[setup] CustomerAnimationAdapter type not found in OpticalShop.Adapters.");
    }
}
else
{
    UnityEngine.Debug.LogWarning("[setup] Customer prefab not found at Assets/Prefabs/Customers/Ccasual_Female_K.prefab");
}

UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestScenes/TestScene_Customers.unity");
UnityEngine.Debug.Log("[setup] TestScene_Customers.unity saved.");