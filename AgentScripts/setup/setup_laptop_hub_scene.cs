// TestScene_LaptopHub.unity setup (Arch-026) — eval_file method-body form.
var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, UnityEditor.SceneManagement.NewSceneMode.Single);

// Position Main Camera looking at office desk/laptop
var cam = UnityEngine.Camera.main;
if (cam != null)
{
    cam.transform.position = new UnityEngine.Vector3(0f, 1.4f, -1.6f);
    cam.transform.LookAt(new UnityEngine.Vector3(0f, 0.9f, 0f));
}

// Office desk + laptop stand-in
var desk = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
desk.name = "OfficeDesk";
desk.transform.position = new UnityEngine.Vector3(0f, 0.4f, 0f);
desk.transform.localScale = new UnityEngine.Vector3(1.6f, 0.8f, 0.8f);

var laptop = UnityEngine.GameObject.CreatePrimitive(UnityEngine.PrimitiveType.Cube);
laptop.name = "OfficeLaptop";
laptop.transform.position = new UnityEngine.Vector3(0f, 0.85f, 0f);
laptop.transform.localScale = new UnityEngine.Vector3(0.4f, 0.04f, 0.3f);

// Core_Director: GameCompositionRoot + AudioCueDatabase
var coreGo = new UnityEngine.GameObject("Core_Director");
var compRoot = coreGo.AddComponent<OpticalShop.Adapters.Composition.GameCompositionRoot>();
var audioDb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Audio/AudioCueDatabase.asset");
var dbField = typeof(OpticalShop.Adapters.Composition.GameCompositionRoot).GetField("_audioCueDatabase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
if (dbField != null) dbField.SetValue(compRoot, audioDb);
UnityEditor.EditorUtility.SetDirty(compRoot);

// [UI_LaptopHub]: UIDocument + LaptopHubViewAdapter + 5 TabViewAdapters
var uiGo = new UnityEngine.GameObject("[UI_LaptopHub]");
var uiDoc = uiGo.AddComponent<UnityEngine.UIElements.UIDocument>();
var panelSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/UI/GamePanelSettings.asset");
var uxml = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/UXML/Laptop/LaptopHub.uxml");
uiDoc.panelSettings = panelSettings;
uiDoc.visualTreeAsset = uxml;

var hubAdapter = uiGo.AddComponent<OpticalShop.Adapters.UI.LaptopHubViewAdapter>();
var priceAdapter = uiGo.AddComponent<OpticalShop.Adapters.UI.Tabs.PriceMatrixTabViewAdapter>();
var stockAdapter = uiGo.AddComponent<OpticalShop.Adapters.UI.Tabs.StockSuppliesTabViewAdapter>();
var financeAdapter = uiGo.AddComponent<OpticalShop.Adapters.UI.Tabs.FinancialReportsTabViewAdapter>();
var rivalAdapter = uiGo.AddComponent<OpticalShop.Adapters.UI.Tabs.RivalIntelTabViewAdapter>();
var upgradesAdapter = uiGo.AddComponent<OpticalShop.Adapters.UI.Tabs.ShopUpgradesTabViewAdapter>();

var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
typeof(OpticalShop.Adapters.UI.LaptopHubViewAdapter).GetField("_priceMatrixAdapter", flags)?.SetValue(hubAdapter, priceAdapter);
typeof(OpticalShop.Adapters.UI.LaptopHubViewAdapter).GetField("_stockSuppliesAdapter", flags)?.SetValue(hubAdapter, stockAdapter);
typeof(OpticalShop.Adapters.UI.LaptopHubViewAdapter).GetField("_financialReportsAdapter", flags)?.SetValue(hubAdapter, financeAdapter);
typeof(OpticalShop.Adapters.UI.LaptopHubViewAdapter).GetField("_rivalIntelAdapter", flags)?.SetValue(hubAdapter, rivalAdapter);
typeof(OpticalShop.Adapters.UI.LaptopHubViewAdapter).GetField("_shopUpgradesAdapter", flags)?.SetValue(hubAdapter, upgradesAdapter);
UnityEditor.EditorUtility.SetDirty(hubAdapter);
UnityEditor.EditorUtility.SetDirty(uiDoc);

UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, "Assets/Scenes/TestScenes/TestScene_LaptopHub.unity");
return $"TestScene_LaptopHub.unity saved (panelSettings={panelSettings != null}, uxml={uxml != null})";
