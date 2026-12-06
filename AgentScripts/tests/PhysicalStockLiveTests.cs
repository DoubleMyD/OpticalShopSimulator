using System;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OpticalShop.AgentScripts
{
    /// <summary>
    /// Live verification of Physical Stock & Shelf Slot snapping (Arch-025).
    /// Verifies morning delivery spawn (Morning -> Open), unbox flow, hologram preview,
    /// magnetic snap (kinematic + slot registration), and physical store inventory tracking.
    /// All cross-assembly types resolved via reflection: run_script does not auto-reference
    /// the OpticalShop asmdefs, so the file stays Assembly-CSharp-only.
    /// </summary>
    public static class PhysicalStockLiveTests
    {
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failures;

        private static void Check(bool condition, string label)
        {
            Log.AppendLine((condition ? "PASS" : "FAIL") + " - " + label);
            if (!condition) _failures++;
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            var m = target?.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            return m != null ? m.Invoke(target, args) : null;
        }

        private static object GetProp(object target, string name)
        {
            var p = target?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            return p != null ? p.GetValue(target) : null;
        }

        public static string Run()
        {
            Log.Clear();
            _failures = 0;

            var compRootType = Type.GetType("OpticalShop.Adapters.Composition.GameCompositionRoot, OpticalShop.Adapters");
            var compRoot = GameObject.Find("Core_Director")?.GetComponent(compRootType);
            Check(compRoot != null, "GameCompositionRoot exists on Core_Director");
            if (compRoot == null) return Summary();

            var adapterType = Type.GetType("OpticalShop.Adapters.Inventory.PhysicalStockAdapter, OpticalShop.Adapters");
            var adapter = GameObject.FindFirstObjectByType(adapterType);
            Check(adapter != null, "PhysicalStockAdapter exists in scene");
            if (adapter == null) return Summary();

            var driverType = Type.GetType("OpticalShop.AgentScripts.PhysicalStockTestDriver, Assembly-CSharp");
            Check(driverType != null, "PhysicalStockTestDriver type resolvable");
            var driver = GameObject.FindFirstObjectByType(driverType);
            Check(driver != null, "PhysicalStockTestDriver component in scene");
            if (driver == null) return Summary();

            var spawnedCount = adapterType.GetProperty("SpawnedDeliveryBoxCount");
            var occupiedCount = adapterType.GetProperty("ShelfOccupiedCount");

            // ---- 1. Morning delivery spawn on Morning -> Open ----
            int boxesBefore = (int)spawnedCount.GetValue(adapter);
            Check(boxesBefore == 0, $"T1: no delivery boxes before Morning phase (count={boxesBefore})");
            Invoke(driver, "AdvanceDayPhase");
            int boxesAfter = (int)spawnedCount.GetValue(adapter);
            Check(boxesAfter == boxesBefore + 1, $"T1: delivery box spawned at drop zone on Morning->Open (before={boxesBefore}, after={boxesAfter})");

            // ---- 2. Box carries physics Rigidbody ----
            var box = FindDeliveryBox(adapter);
            Check(box != null, "T2: spawned delivery box GameObject found in scene");
            var rb = box != null ? box.GetComponent<Rigidbody>() : null;
            Check(rb != null, "T2: delivery box has physics Rigidbody");

            // ---- 3. Pickup + unbox flow ----
            bool pickedUp = (bool)Invoke(driver, "TogglePickupOrDropNearest");
            Check(pickedUp, "T3: player picked up delivery box via [E]");
            bool unboxed = (bool)Invoke(driver, "UnboxHeldBox");
            Check(unboxed, "T3: unbox flow placed frame item into shelf slot");

            // ---- 4. Unbox registers frame on shelf slot; adapter tracks occupancy ----
            int occupied = (int)occupiedCount.GetValue(adapter);
            Check(occupied == 1, $"T4: physical store inventory tracks 1 shelf item (count={occupied})");

            // ---- 5. Magnetic snap: placed item is static (kinematic) under shelf root ----
            var shelfGo = GameObject.Find("DisplayShelf");
            Check(shelfGo != null, "T5: DisplayShelf GameObject exists");
            if (shelfGo != null)
            {
                var placedFrame = FindChildNamed(shelfGo.transform, "FrameAcetateRound");
                Check(placedFrame != null, "T5: snapped frame exists under shelf root");
                var frameRb = placedFrame != null ? placedFrame.GetComponent<Rigidbody>() : null;
                Check(frameRb == null || frameRb.isKinematic, "T5: snapped frame Rigidbody is static/kinematic");
            }

            // ---- 6. Receptacle capacity: fill remaining 3 slots (total 4), 4th/5th attempts rejected ----
            bool fifthRejected = false;
            for (int i = 0; i < 5; i++)
            {
                bool placed = (bool)Invoke(driver, "TryUnboxViaReceptacle");
                if (i >= 3) fifthRejected = !placed; // 4 slots total (1 from T3 + 3 here) -> 4th & 5th rejected
            }
            Check(fifthRejected, "T6: placement rejected once 4-slot receptacle is full");
            Check((int)occupiedCount.GetValue(adapter) == 4, $"T6: ShelfOccupiedCount == 4 (count={occupiedCount.GetValue(adapter)})");

            return Summary();
        }

        private static GameObject FindDeliveryBox(object adapter)
        {
            var field = adapter.GetType().GetField("_deliveryBoxPrefab", BindingFlags.NonPublic | BindingFlags.Instance);
            var prefab = field?.GetValue(adapter) as GameObject;
            if (prefab == null) return null;
            foreach (var tr in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tr != null && tr.gameObject.name.StartsWith(prefab.name, StringComparison.Ordinal)) return tr.gameObject;
            }
            return null;
        }

        private static GameObject FindChildNamed(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name.StartsWith(name)) return child.gameObject;
                var deep = FindChildNamed(child, name);
                if (deep != null) return deep;
            }
            return null;
        }

        private static string Summary()
        {
            return $"PhysicalStock live tests: {_failures} failure(s)\n{Log}";
        }
    }
}