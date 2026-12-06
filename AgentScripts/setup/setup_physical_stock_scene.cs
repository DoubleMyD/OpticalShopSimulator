// TestScene_PhysicalStock.unity setup (Arch-025) — eval_file method-body form.
// Physical stock test scene: sidewalk drop zone, shop floor, player, composition root,
// shelf with 4 ShelfSlot trigger slots, PhysicalStockAdapter + test driver.
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);

// --- Shop floor (showroom) ---
var floor = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Plane);
floor.name = "ShopFloor";
floor.transform.localScale = new UnityEngine.Vector3(2f, 1f, 2f);
floor.transform.position = new UnityEngine.Vector3(0f, 0f, 0f);

// --- Sidewalk drop zone outside shop (negative Z = outside) ---
var dropZone = new UnityEngine.GameObject("SidewalkDropZone");
dropZone.transform.position = new UnityEngine.Vector3(0f, 0f, -6f);

// --- Player capsule at shop entrance, tagged Player ---
var player = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Capsule);
player.name = "Player";
player.tag = "Player";
player.transform.position = new UnityEngine.Vector3(0f, 1f, 0f);

// PickupAddon so the test driver can pick up delivery boxes headlessly
var pickupType = System.Type.GetType("Blocks.Gameplay.Pickup.PickupAddon, Assembly-CSharp");
if (pickupType != null)
{
    var pickup = player.AddComponent(pickupType);
    var initMethod = pickupType.GetMethod("Initialize");
    initMethod?.Invoke(pickup, new object[] { player });
    UnityEngine.Debug.Log("[setup] Player PickupAddon added + initialized.");
}
else
{
    UnityEngine.Debug.LogWarning("[setup] PickupAddon type not found in Assembly-CSharp.");
}

// --- Core_Director: composition root + audio cue database ---
var coreGo = new UnityEngine.GameObject("Core_Director");
var compRoot = coreGo.AddComponent<OpticalShop.Adapters.Composition.GameCompositionRoot>();
var audioDb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Audio/AudioCueDatabase.asset");
var dbField = typeof(OpticalShop.Adapters.Composition.GameCompositionRoot).GetField("_audioCueDatabase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
if (dbField != null) dbField.SetValue(compRoot, audioDb);
UnityEditor.EditorUtility.SetDirty(compRoot);

// --- Shelf with 4 ShelfSlot trigger children ---
var shelfPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/Shleves/(Prb)Desk1 Shelf.prefab");
UnityEngine.GameObject shelf;
if (shelfPrefab != null)
{
    shelf = UnityEngine.Object.Instantiate(shelfPrefab, new UnityEngine.Vector3(0f, 0f, 3f), UnityEngine.Quaternion.identity);
    shelf.name = "DisplayShelf";
}
else
{
    UnityEngine.Debug.LogWarning("[setup] Shelf prefab not found — creating empty shelf stand-in.");
    shelf = new UnityEngine.GameObject("DisplayShelf");
    shelf.transform.position = new UnityEngine.Vector3(0f, 0f, 3f);
    var shelfCol = shelf.AddComponent<BoxCollider>();
    shelfCol.size = new UnityEngine.Vector3(1f, 1f, 0.3f);
}

// 4 slot anchors under shelf root, tagged ShelfSlot, with trigger BoxColliders
var slotAnchors = new UnityEngine.Transform[4];
for (int i = 0; i < 4; i++)
{
    var slot = new UnityEngine.GameObject("Slot_" + (i + 1));
    slot.tag = "ShelfSlot";
    slot.transform.SetParent(shelf.transform, false);
    slot.transform.localPosition = new UnityEngine.Vector3(-0.45f + i * 0.3f, 0.9f, 0f);
    var col = slot.AddComponent<BoxCollider>();
    col.size = new UnityEngine.Vector3(0.3f, 0.2f, 0.3f);
    col.isTrigger = true;
    slotAnchors[i] = slot.transform;
}

// Wire receptacle slot anchors if shelf carries ItemReceptacle
var receptacleType = System.Type.GetType("Blocks.Gameplay.Stations.Placement.ItemReceptacle, Assembly-CSharp");
if (receptacleType != null)
{
    var receptacle = shelf.GetComponent(receptacleType);
    if (receptacle != null)
    {
        var setSlots = receptacleType.GetMethod("SetSlotAnchors");
        setSlots?.Invoke(receptacle, new object[] { slotAnchors });
        UnityEngine.Debug.Log("[setup] Shelf ItemReceptacle wired with 4 slot anchors.");
    }
    else
    {
        UnityEngine.Debug.LogWarning("[setup] Shelf prefab has no ItemReceptacle — adding one.");
        receptacle = shelf.AddComponent(receptacleType);
        var setSlots2 = receptacleType.GetMethod("SetSlotAnchors");
        setSlots2?.Invoke(receptacle, new object[] { slotAnchors });
    }
}
else
{
    UnityEngine.Debug.LogWarning("[setup] ItemReceptacle type not found in Assembly-CSharp.");
}

// --- PhysicalStockAdapter with serialized field wiring ---
var stockGo = new UnityEngine.GameObject("PhysicalStockManager");
var adapterType = System.Type.GetType("OpticalShop.Adapters.Inventory.PhysicalStockAdapter, OpticalShop.Adapters");
if (adapterType != null)
{
    var adapter = stockGo.AddComponent(adapterType);
    var dropField = adapterType.GetField("_deliveryDropZone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    dropField?.SetValue(adapter, dropZone.transform);
    var boxPrefabField = adapterType.GetField("_deliveryBoxPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    var boxPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/Inventory/CCardboard Box (Closed).prefab");
    boxPrefabField?.SetValue(adapter, boxPrefab);
    UnityEditor.EditorUtility.SetDirty(adapter);
    UnityEngine.Debug.Log("[setup] PhysicalStockAdapter wired: dropZone=" + (dropZone != null) + ", boxPrefab=" + (boxPrefab != null));
}
else
{
    UnityEngine.Debug.LogWarning("[setup] PhysicalStockAdapter type not found in OpticalShop.Adapters.");
}

// --- Test driver (Assembly-CSharp; references adapter + shelf) ---
var driverType = System.Type.GetType("OpticalShop.AgentScripts.PhysicalStockTestDriver, Assembly-CSharp");
if (driverType != null)
{
    var driver = stockGo.AddComponent(driverType);
    var driverAdapterField = driverType.GetField("stockAdapter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    driverAdapterField?.SetValue(driver, stockGo.GetComponent(adapterType));
    var driverShelfField = driverType.GetField("shelfReceptacleRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    driverShelfField?.SetValue(driver, shelf.transform);
    UnityEditor.EditorUtility.SetDirty(driver);
    UnityEngine.Debug.Log("[setup] PhysicalStockTestDriver attached.");
}
else
{
    UnityEngine.Debug.LogWarning("[setup] PhysicalStockTestDriver type not found in Assembly-CSharp.");
}

UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestScenes/TestScene_PhysicalStock.unity");
UnityEngine.Debug.Log("[setup] TestScene_PhysicalStock.unity saved.");