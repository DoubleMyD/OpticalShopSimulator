using System.Collections.Generic;
using Blocks.Gameplay.Pickup;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Domain.DayCycle;
using UnityEngine;

namespace OpticalShop.AgentScripts
{
    /// <summary>
    /// Interactive test harness for Physical Stock & Shelf Slot snapping (Arch-025).
    /// Drives the morning delivery flow end-to-end: box arrival -> carry -> unbox -> shelf snap.
    /// Hotkeys: [1] Advance day phase (Morning -> Open spawns delivery boxes),
    /// [E] Pick up / Drop nearest pickup target, [Q] Unbox held delivery box to next empty shelf slot.
    /// Lives outside Assets/ (Assembly-CSharp) because the Blocks.* framework types it touches
    /// are not visible from the OpticalShop.Adapters asmdef.
    /// Uses UnityEngine.InputSystem.
    /// </summary>
    public class PhysicalStockTestDriver : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private PhysicalStockAdapter stockAdapter;
        [SerializeField] private Transform shelfReceptacleRoot;

        [Header("Test Values")]
        [SerializeField] private string frameItemId = "frame_acetate_round";
        [SerializeField] private int shelfSlotIndex = 0;

        private PhysicalStockAdapter _adapter;
        private PickupAddon _held;
#if ENABLE_INPUT_SYSTEM
        private UnityEngine.InputSystem.Keyboard _kb;
#endif

        private void Awake()
        {
            _adapter = stockAdapter != null ? stockAdapter : GetComponent<PhysicalStockAdapter>();
            if (shelfReceptacleRoot == null)
            {
                var shelf = GameObject.FindGameObjectWithTag("ShelfSlot");
                shelfReceptacleRoot = shelf != null ? shelf.transform.root : null;
            }
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            _kb = UnityEngine.InputSystem.Keyboard.current;
#endif
        }

        private void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            return;
#endif
            if (_kb == null) return;

            if (_kb.digit1Key.wasPressedThisFrame) AdvanceDayPhase();
            if (_kb.eKey.wasPressedThisFrame) TogglePickupOrDropNearest();
            if (_kb.qKey.wasPressedThisFrame) UnboxHeldBox();
        }

        #region Public Test API (used by live tests)

        /// <summary>
        /// Advances the day cycle to the next Morning phase (Night -> Morning),
        /// triggering PhysicalStockAdapter.ProcessMorningDeliveries().
        /// </summary>
        public void AdvanceDayPhase()
        {
            var root = GameCompositionRoot.Instance;
            if (root == null)
            {
                Debug.Log("[PhysicalStockTestDriver] No GameCompositionRoot in scene.");
                return;
            }
            var dayCycle = root.DayCycleRepository.GetDayCycle();
            int guard = 0;
            while (dayCycle.CurrentPhase != DayPhase.Night && guard < 5)
            {
                root.AdvanceDayPhase();
                guard++;
            }
            // Night -> Morning emits PhaseChangedDomainEvent(Night, Morning)
            root.AdvanceDayPhase();
        }

        public bool TogglePickupOrDropNearest()
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                Debug.Log("[PhysicalStockTestDriver] No Player tag in scene.");
                return false;
            }

            var pickupAddon = player.GetComponentInChildren<PickupAddon>(true);
            if (pickupAddon == null)
            {
                pickupAddon = player.AddComponent<PickupAddon>();
                pickupAddon.Initialize(player);
            }

            if (_held == null)
            {
                var nearest = NearestPickable(player);
                if (nearest == null)
                {
                    Debug.Log("[PhysicalStockTestDriver] No PickableObject found in scene.");
                    return false;
                }
                pickupAddon.TryPickUp(nearest);
                if (pickupAddon.HeldItem == null)
                {
                    Debug.Log($"[PhysicalStockTestDriver] Failed to pick up '{nearest.name}'.");
                    return false;
                }
                _held = pickupAddon;
                Debug.Log($"[PhysicalStockTestDriver] Picked up '{nearest.name}'.");
            }
            else
            {
                _held.TryPickUp(null);
                _held = null;
                Debug.Log("[PhysicalStockTestDriver] Dropped held object.");
            }
            return true;
        }

        public bool UnboxHeldBox()
        {
            if (_held == null || !(_held.HeldItem is Blocks.Gameplay.Inventory.DeliveryBox))
            {
                Debug.Log("[PhysicalStockTestDriver] Not holding a delivery box — pick one up with [E].");
                return false;
            }
            bool ok = TryUnboxViaReceptacle();
            Debug.Log(ok
                ? $"[PhysicalStockTestDriver] Unboxed item into shelf slot {shelfSlotIndex}."
                : "[PhysicalStockTestDriver] Unbox failed — check shelf receptacle wiring.");
            return ok;
        }

        /// <summary>Direct unbox through the shelf receptacle, bypassing Box UI state.</summary>
        public bool TryUnboxViaReceptacle()
        {
            if (shelfReceptacleRoot == null) return false;
            var shelf = shelfReceptacleRoot.GetComponent<Blocks.Gameplay.Stations.Shelves.ShelfInteractable>();
            var receptacle = shelf != null ? shelf.Receptacle : shelfReceptacleRoot.GetComponent<Blocks.Gameplay.Stations.Placement.ItemReceptacle>();
            if (receptacle == null) return false;

            var frameObj = InstantiateFrame();
            bool ok = receptacle.TryPlaceItem(frameObj, -1);
            if (ok)
            {
                int placedIdx = shelfSlotIndex;
                for (int i = 0; i < receptacle.Slots.Count; i++)
                {
                    if (receptacle.Slots[i].PlacedObject == frameObj)
                    {
                        placedIdx = i;
                        break;
                    }
                }
                _adapter?.RecordShelfItemPlacement(frameItemId, placedIdx);
            }
            else if (frameObj != null)
            {
                Destroy(frameObj);
            }
            return ok;
        }

        private GameObject InstantiateFrame()
        {
#if UNITY_EDITOR
            var framePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Inventory/CatalogItems/FrameAcetateRound.prefab");
            if (framePrefab != null) return Instantiate(framePrefab);
#endif
            return new GameObject(frameItemId);
        }

        private PickableObject NearestPickable(GameObject player)
        {
            PickableObject nearest = null;
            float best = float.MaxValue;
            foreach (var p in FindObjectsByType<PickableObject>(FindObjectsSortMode.None))
            {
                if (p == null) continue;
                float d = Vector3.Distance(p.transform.position, player.transform.position);
                if (d < best) { best = d; nearest = p; }
            }
            return nearest;
        }

        #endregion
    }
}