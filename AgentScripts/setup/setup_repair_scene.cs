// TestScene_RepairBench.unity setup (Arch-023) — eval_file method-body form.
var setupScene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects, UnityEditor.SceneManagement.NewSceneMode.Single);

// Core_Director: composition root + audio cue database
var coreGo = new UnityEngine.GameObject("Core_Director");
var compRoot = coreGo.AddComponent<OpticalShop.Adapters.Composition.GameCompositionRoot>();
var audioDb = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.ScriptableObject>("Assets/Audio/AudioCueDatabase.asset");
var dbField = typeof(OpticalShop.Adapters.Composition.GameCompositionRoot).GetField("_audioCueDatabase", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
dbField.SetValue(compRoot, audioDb);
UnityEditor.EditorUtility.SetDirty(compRoot);

// RepairBench_Station: clean-architecture bridge + interactive test driver
var stationGo = new UnityEngine.GameObject("RepairBench_Station");
stationGo.AddComponent<OpticalShop.Adapters.Stations.RepairBenchStationBridge>();
stationGo.AddComponent<OpticalShop.Adapters.Stations.RepairBenchTestDriver>();

// [UI_RepairBench]: UIDocument overlay bound to RepairWorkbenchOverlay.uxml
var uiGo = new UnityEngine.GameObject("[UI_RepairBench]");
var uidoc = uiGo.AddComponent<UnityEngine.UIElements.UIDocument>();
var uxml = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.VisualTreeAsset>("Assets/UI/UXML/Stations/RepairWorkbench/RepairWorkbenchOverlay.uxml");
var panelSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.UIElements.PanelSettings>("Assets/OthersAssets/Starter Assets/Runtime/Mobile/UI/TouchScreenInputPanelSetting.asset");
var docType = typeof(UnityEngine.UIElements.UIDocument);
var sourceProp = docType.GetProperty("sourceAsset", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
if (sourceProp != null && sourceProp.CanWrite) sourceProp.SetValue(uidoc, uxml);
else
{
    var sourceField = docType.GetField("sourceAsset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
    if (sourceField != null) sourceField.SetValue(uidoc, uxml);
}
var panelField = typeof(UnityEngine.UIElements.UIDocument).GetField("m_PanelSettings", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
if (panelField != null) panelField.SetValue(uidoc, panelSettings);
UnityEditor.EditorUtility.SetDirty(uidoc);

UnityEditor.SceneManagement.EditorSceneManager.SaveScene(setupScene, "Assets/Scenes/TestScenes/TestScene_RepairBench.unity");