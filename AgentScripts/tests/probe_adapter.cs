// Probe PhysicalStockAdapter subscription + manual delivery spawn.
var adapterType = System.Type.GetType("OpticalShop.Adapters.Inventory.PhysicalStockAdapter, OpticalShop.Adapters");
var rootType = System.Type.GetType("OpticalShop.Adapters.Composition.GameCompositionRoot, OpticalShop.Adapters");
var root = rootType.GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
UnityEngine.Debug.Log($"[probe-adapter] root={root != null}");

var adapter = UnityEngine.Object.FindFirstObjectByType(adapterType) as UnityEngine.Component;
UnityEngine.Debug.Log($"[probe-adapter] adapter={adapter != null} activeInHierarchy={(adapter != null ? adapter.gameObject.activeInHierarchy : false)}");

if (adapter != null)
{
    var spawnMethod = adapterType.GetMethod("ProcessMorningDeliveries", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
    spawnMethod?.Invoke(adapter, null);
    var countProp = adapterType.GetProperty("SpawnedDeliveryBoxCount");
    UnityEngine.Debug.Log($"[probe-adapter] manual spawn count={countProp?.GetValue(adapter)}");
}
return "done";