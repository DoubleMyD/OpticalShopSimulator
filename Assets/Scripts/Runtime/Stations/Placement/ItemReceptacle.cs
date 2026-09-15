using System;
using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Placement
{
    /// <summary>
    /// Serves as the central coordinator and single source of truth for items contained within a physical station,
    /// display shelf, customer desk bowl, or crafting workbench.
    /// 
    /// WHY THIS CLASS EXISTS:
    /// In a tactile 3D simulation game, items constantly transition between player hands, physical storage,
    /// display racks, and customer transactions. ItemReceptacle unifies:
    /// 1. Slot assignment and capacity management.
    /// 2. Physical transform parenting and kinematic locking.
    /// 3. Automatic detection when an item is picked up directly by the player.
    /// 4. Persistence mapping to JSON save files.
    /// </summary>
    [DisallowMultipleComponent]
    public class ItemReceptacle : MonoBehaviour
    {
        [Header("Identity & Persistence")]
        [Tooltip("Unique identifier used to map saved items in JSON save data (e.g. 'shelf_unit_01', 'desk_bowl').")]
        [SerializeField] private string receptacleId = "receptacle_01";

        [Header("Slot Configuration")]
        [Tooltip("Predefined slot anchors. If assigned, items snap precisely to these transforms.")]
        [SerializeField] private Transform[] initialSlotAnchors;

        [Tooltip("Maximum number of items this receptacle can hold when using dynamic/radial positioning.")]
        [SerializeField] private int maxCapacity = 4;

        [Tooltip("Transform center point used for dynamic layouts and proximity queries. Defaults to this transform.")]
        [SerializeField] private Transform receptacleCenter;

        [Tooltip("Radius around receptacleCenter used for dynamic non-overlapping radial layout.")]
        [SerializeField] private float dynamicLayoutRadius = 0.35f;

        private readonly List<ItemSlot> m_slots = new();
        private IPlacementFilter m_activeFilter = new OpenPlacementFilter();

        public string ReceptacleId => receptacleId;
        public IReadOnlyList<ItemSlot> Slots => m_slots;
        public int Capacity => m_slots.Count;
        public int OccupiedCount => m_slots.Count(s => s.IsOccupied);
        public bool IsFull => OccupiedCount >= Capacity;
        public Transform CenterTransform => receptacleCenter != null ? receptacleCenter : transform;

        /// <summary>Fired when an item is successfully placed into a slot.</summary>
        public event Action<ItemSlot, GameObject> OnItemPlaced;

        /// <summary>Fired when an item is removed from a slot (either picked up by player or consumed).</summary>
        public event Action<ItemSlot, GameObject> OnItemRemoved;

        /// <summary>Fired when an item is rejected or placed in violation of placement rules (for audio/visual feedback).</summary>
        public event Action<GameObject, string, string> OnWrongItemPlaced;

        private void Awake()
        {
            if (receptacleCenter == null)
                receptacleCenter = transform;

            InitializeSlots();
        }

        /// <summary>
        /// Initializes the slot collection from predefined anchors or creates dynamic virtual slots.
        /// WHY: Supports both rigid display furniture (fixed slots) and flexible drop containers (bowls/bins).
        /// </summary>
        public void InitializeSlots()
        {
            m_slots.Clear();

            if (initialSlotAnchors != null && initialSlotAnchors.Length > 0)
            {
                for (int i = 0; i < initialSlotAnchors.Length; i++)
                {
                    m_slots.Add(new ItemSlot(i, initialSlotAnchors[i]));
                }
            }
            else
            {
                // Dynamic layout: allocate virtual slots without fixed anchor transforms
                int count = Mathf.Max(1, maxCapacity);
                for (int i = 0; i < count; i++)
                {
                    m_slots.Add(new ItemSlot(i, null));
                }
            }
        }

        /// <summary>
        /// Reconfigures predefined slot anchors at runtime (e.g. from station setup).
        /// </summary>
        public void SetSlotAnchors(Transform[] anchors)
        {
            initialSlotAnchors = anchors;
            InitializeSlots();
        }

        /// <summary>
        /// Plugs in an active validation filter (e.g. CategoryPlacementFilter or CustomerRequestFilter).
        /// WHY: Enables stations to change acceptance rules dynamically without re-instantiating components.
        /// </summary>
        public void SetFilter(IPlacementFilter filter)
        {
            m_activeFilter = filter ?? new OpenPlacementFilter();
        }

        /// <summary>
        /// Retrieves the active placement filter.
        /// </summary>
        public IPlacementFilter GetFilter() => m_activeFilter;

        /// <summary>
        /// Attempts to place a GameObject into the receptacle.
        /// Handles ID extraction, filter validation, physics locking, and parenting.
        /// </summary>
        /// <param name="itemObj">The GameObject to place (can be child containing ItemDataProxy).</param>
        /// <param name="targetSlotIndex">Specific target slot, or -1 for next available.</param>
        /// <param name="allowWrongItemPlacement">If true, wrong items are physically accepted but fire OnWrongItemPlaced.</param>
        /// <returns>True if placed, false if rejected or full.</returns>
        public bool TryPlaceItem(GameObject itemObj, int targetSlotIndex = -1, bool allowWrongItemPlacement = false)
        {
            if (itemObj == null) return false;

            var (itemId, rootItemObj) = GetItemIdFromObject(itemObj);
            if (string.IsNullOrEmpty(itemId) || rootItemObj == null)
            {
                Debug.LogWarning($"[ItemReceptacle:{receptacleId}] Rejected '{itemObj.name}': No ItemDataProxy found.");
                return false;
            }

            // Check if already in this receptacle
            if (m_slots.Any(s => s.PlacedObject == rootItemObj))
            {
                return false;
            }

            // Determine target slot
            int slotIdx = targetSlotIndex;
            if (slotIdx < 0 || slotIdx >= m_slots.Count || m_slots[slotIdx].IsOccupied)
            {
                slotIdx = FindFirstEmptySlotIndex();
                if (slotIdx == -1)
                {
                    Debug.Log($"[ItemReceptacle:{receptacleId}] Placement failed: Receptacle is full.");
                    return false;
                }
            }

            // Validate against active filter
            bool isValid = m_activeFilter.CanAcceptItem(rootItemObj, itemId, slotIdx, out string reason);
            if (!isValid && !allowWrongItemPlacement)
            {
                Debug.Log($"[ItemReceptacle:{receptacleId}] Item '{itemId}' rejected: {reason}");
                return false;
            }

            // Execute physical placement
            ItemSlot targetSlot = m_slots[slotIdx];
            targetSlot.SetItem(rootItemObj, itemId);

            ApplyPhysicalPlacement(rootItemObj, targetSlot);

            if (!isValid)
            {
                OnWrongItemPlaced?.Invoke(rootItemObj, itemId, reason);
            }

            OnItemPlaced?.Invoke(targetSlot, rootItemObj);
            return true;
        }

        /// <summary>
        /// Positions and parents the physical GameObject cleanly, locking physics so it rests stably.
        /// WHY: Resets linear/angular velocities and enables colliders so the item can still be picked up.
        /// </summary>
        private void ApplyPhysicalPlacement(GameObject obj, ItemSlot slot)
        {
            Transform anchor = slot.SlotAnchor;

            if (anchor != null)
            {
                obj.transform.SetParent(anchor);
                obj.transform.position = anchor.position;
                obj.transform.rotation = anchor.rotation;
            }
            else
            {
                // Dynamic non-overlapping radial layout around receptacleCenter
                obj.transform.SetParent(CenterTransform);
                int totalCapacity = Mathf.Max(1, m_slots.Count);
                float angle = (360f / totalCapacity) * slot.SlotIndex;
                Vector3 offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * dynamicLayoutRadius;

                obj.transform.position = CenterTransform.position + offset;
                obj.transform.rotation = Quaternion.Euler(0, UnityEngine.Random.Range(0, 360), 0);
            }

            if (obj.TryGetComponent<Rigidbody>(out var rb))
            {
                if(rb.isKinematic == false)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }

            // Ensure colliders remain enabled so the player can interact with and pick the item back up
            var colliders = obj.GetComponentsInChildren<Collider>();
            foreach (var col in colliders)
            {
                col.enabled = true;
            }
        }

        /// <summary>
        /// Removes an item from a specific slot index and clears slot state.
        /// </summary>
        public GameObject RemoveItem(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= m_slots.Count) return null;

            ItemSlot slot = m_slots[slotIndex];
            if (!slot.IsOccupied) return null;

            GameObject removedObj = slot.PlacedObject;
            slot.Clear();

            if (removedObj != null && removedObj.transform.parent == (slot.SlotAnchor ?? CenterTransform))
            {
                removedObj.transform.SetParent(null);
            }

            OnItemRemoved?.Invoke(slot, removedObj);
            return removedObj;
        }

        /// <summary>
        /// Clears all slots. Optionally destroys physical GameObjects (e.g. on customer purchase).
        /// </summary>
        public void ClearAll(bool destroyObjects = false)
        {
            for (int i = 0; i < m_slots.Count; i++)
            {
                var slot = m_slots[i];
                if (slot.IsOccupied)
                {
                    GameObject obj = slot.PlacedObject;
                    slot.Clear();

                    if (obj != null)
                    {
                        if (destroyObjects)
                        {
                            var colliders = obj.GetComponentsInChildren<Collider>();
                            foreach (var col in colliders) col.enabled = false;
                            obj.SetActive(false);
                            Destroy(obj);
                        }
                        else
                        {
                            obj.transform.SetParent(null);
                        }
                    }

                    OnItemRemoved?.Invoke(slot, obj);
                }
            }
        }

        private void Update()
        {
            // Continuously synchronize slot occupancy when players pick up items directly off the receptacle
            for (int i = 0; i < m_slots.Count; i++)
            {
                var slot = m_slots[i];
                if (slot.IsOccupied)
                {
                    Transform expectedParent = slot.SlotAnchor != null ? slot.SlotAnchor : CenterTransform;
                    if (slot.PlacedObject == null || slot.PlacedObject.transform.parent != expectedParent)
                    {
                        GameObject removedObj = slot.PlacedObject;
                        slot.Clear();
                        OnItemRemoved?.Invoke(slot, removedObj);
                    }
                }
            }
        }

        public int FindFirstEmptySlotIndex()
        {
            for (int i = 0; i < m_slots.Count; i++)
            {
                if (!m_slots[i].IsOccupied) return i;
            }
            return -1;
        }

        public ItemSlot GetSlot(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < m_slots.Count) return m_slots[slotIndex];
            return null;
        }

        /// <summary>
        /// Extracts the economy ItemId and root item GameObject from a given GameObject or its hierarchy.
        /// </summary>
        public static (string itemId, GameObject rootObj) GetItemIdFromObject(GameObject obj)
        {
            if (obj == null) return (null, null);

            var proxy = obj.GetComponentInChildren<ItemDataProxy>();
            if (proxy != null && !string.IsNullOrEmpty(proxy.ItemId))
            {
                return (proxy.ItemId, proxy.gameObject);
            }

            return (null, null);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector3 center = CenterTransform.position;
            Gizmos.DrawWireSphere(center, dynamicLayoutRadius);
        }
    }
}
