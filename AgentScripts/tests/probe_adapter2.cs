// Probe adapter serialized fields + count logic.
var adapterType = System.Type.GetType("OpticalShop.Adapters.Inventory.PhysicalStockAdapter, OpticalShop.Adapters");
var adapter = UnityEngine.Object.FindFirstObjectByType(adapterType) as UnityEngine.Component;
var dropField = adapterType.GetField("_deliveryDropZone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var boxField = adapterType.GetField("_deliveryBoxPrefab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var drop = dropField?.GetValue(adapter);
var box = boxField?.GetValue(adapter);
UnityEngine.Debug.Log($"[probe-adapter2] dropZone={(drop != null ? ((UnityEngine.Transform)drop).position.ToString() : "NULL")} boxPrefab={(box != null ? ((UnityEngine.GameObject)box).name : "NULL")}");

var countProp = adapterType.GetProperty("SpawnedDeliveryBoxCount");
int before = (int)countProp.GetValue(adapter);
// Manually instantiate a box at drop zone and recount
if (drop != null && box != null)
{
    UnityEngine.Object.Instantiate((UnityEngine.GameObject)box, ((UnityEngine.Transform)drop).position, UnityEngine.Quaternion.identity);
}
int after = (int)countProp.GetValue(adapter);
UnityEngine.Debug.Log($"[probe-adapter2] count before={before} after={after}");
return "done";