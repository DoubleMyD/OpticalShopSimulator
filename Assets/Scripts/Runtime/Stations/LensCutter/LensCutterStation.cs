using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.Placement;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Optical Lab Workbench StationComponent representing the Lens Cutter Machine (GDD Section 7).
    /// 
    /// ROLE IN THE MAIN GAME LOOP:
    /// 1. Accepts a raw Frame and uncut Lens placed by the player.
    /// 2. Starts the interactive Lens Cutting minigame (thermal stress vs damping).
    /// 3. Assembles the cut lenses and frame into a finished GlassesItem.
    /// 4. Player takes the finished GlassesItem and places it in the CustomerDeskStation bowl to fulfill customer orders.
    /// </summary>
    public class LensCutterStation : StationComponent
    {
        [Header("Configuration")]
        [SerializeField] private LensCutterConfig config;
        [SerializeField] private int machineTier = 1;

        [Header("Item Slots & Anchors")]
        [Tooltip("Transform anchor where the inserted frame sits in the machine.")]
        [SerializeField] private Transform frameSlotAnchor;

        [Tooltip("Transform anchor where the inserted uncut lens sits in the machine.")]
        [SerializeField] private Transform lensSlotAnchor;

        [Tooltip("Transform anchor where the assembled finished glasses appear.")]
        [SerializeField] private Transform outputSlotAnchor;

        [Tooltip("Optional player stance position during cutting minigame.")]
        [SerializeField] private Transform playerMinigameStance;

        [Header("Prefabs & Visuals")]
        [Tooltip("Prefab instantiated when assembling the finished glasses.")]
        [SerializeField] private GameObject defaultGlassesPrefab;

        [Header("Audio")]
        [SerializeField] private SoundDef cutStartSoundDef;
        [SerializeField] private SoundDef shatterSoundDef;
        [SerializeField] private SoundDef assemblyCompleteSoundDef;

        [Header("Input System Events")]
        [SerializeField] private GameEvent onSwitchToMinigameInputMap;
        [SerializeField] private GameEvent onSwitchToPlayerInputMap;
        [SerializeField] private GameEvent onMinigameSecondaryActionPressed;
        [SerializeField] private GameEvent onMinigameSecondaryActionReleased;
        [SerializeField] private GameEvent onMinigameCancelPressed;

        // Loaded item references
        private GameObject m_loadedFrameObj;
        private string m_loadedFrameItemId;

        private GameObject m_loadedLensObj;
        private string m_loadedLensItemId;

        private GameObject m_finishedGlassesObj;

        public bool HasFrame => !string.IsNullOrEmpty(m_loadedFrameItemId);
        public bool HasLens => !string.IsNullOrEmpty(m_loadedLensItemId);
        public bool HasFinishedProduct => m_finishedGlassesObj != null;
        public bool IsMachineReady => HasFrame && HasLens && !HasFinishedProduct && LensCutterSession.Active == null;
        public int MachineTier => machineTier;

        /// <summary>Upgrades the machine tier (e.g. from Laptop unlock matrix Tier 1 -> Tier 2).</summary>
        public void SetMachineTier(int tier)
        {
            machineTier = Mathf.Clamp(tier, 1, 2);
            Debug.Log($"[LensCutterStation] Upgraded machine to Tier {machineTier}.");
        }

        #region StationComponent & IInteractable Overrides

        protected override bool OnCanBeFocused(GameObject interactor) => true;

        protected override bool OnCanInteract(GameObject interactor)
        {
            if (LensCutterSession.Active != null) return false;

            if (HasFinishedProduct) return true;

            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup != null && pickup.HeldItem != null)
            {
                GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
                var (itemId, _) = ItemReceptacle.GetItemIdFromObject(heldObj);

                if (!string.IsNullOrEmpty(itemId))
                {
                    if (IsFrameItem(itemId) && !HasFrame) return true;
                    if (IsLensItem(itemId) && !HasLens) return true;
                }
            }

            return IsMachineReady;
        }

        public override string InteractionPromptText
        {
            get
            {
                if (HasFinishedProduct)
                    return "Take Assembled Glasses";

                if (IsMachineReady)
                    return "Start Lens Cutting (Space to Damp Stress)";

                if (!HasFrame && !HasLens)
                    return "Insert Frame & Uncut Lens";

                if (!HasFrame)
                    return "Insert Frame";

                if (!HasLens)
                    return "Insert Uncut Lens";

                return promptText;
            }
        }

        protected override void OnInteract(GameObject interactor)
        {
            // 1. If finished product is sitting on the tray, pick it up
            if (HasFinishedProduct)
            {
                var pickup = interactor.GetComponent<PickupAddon>();
                var pickable = m_finishedGlassesObj.GetComponent<IPickableItem>();
                if (pickup != null && pickable != null)
                {
                    pickup.TryPickUp(pickable);
                    m_finishedGlassesObj = null;
                }
                return;
            }

            // 2. Check if player is holding an item to insert into the machine
            var pickupAddon = interactor.GetComponent<PickupAddon>();
            if (pickupAddon != null && pickupAddon.HeldItem != null)
            {
                GameObject heldObj = (pickupAddon.HeldItem as MonoBehaviour)?.gameObject;
                var (itemId, rootObj) = ItemReceptacle.GetItemIdFromObject(heldObj);

                if (!string.IsNullOrEmpty(itemId))
                {
                    if (IsFrameItem(itemId) && !HasFrame)
                    {
                        InsertFrame(rootObj != null ? rootObj : heldObj, itemId, pickupAddon);
                        return;
                    }

                    if (IsLensItem(itemId) && !HasLens)
                    {
                        InsertLens(rootObj != null ? rootObj : heldObj, itemId, pickupAddon);
                        return;
                    }
                }
            }

            // 3. If machine is fully loaded with both materials, launch cutting minigame
            if (IsMachineReady)
            {
                StartCuttingSession();
            }
        }

        #endregion

        #region Material Loading

        private void InsertFrame(GameObject frameObj, string frameId, PickupAddon pickup)
        {
            pickup.TransferItem();
            m_loadedFrameObj = frameObj;
            m_loadedFrameItemId = frameId;

            frameObj.transform.SetParent(frameSlotAnchor != null ? frameSlotAnchor : transform);
            frameObj.transform.localPosition = Vector3.zero;
            frameObj.transform.localRotation = Quaternion.identity;

            if (frameObj.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            Debug.Log($"[LensCutterStation] Frame '{frameId}' inserted into cutter.");
        }

        private void InsertLens(GameObject lensObj, string lensId, PickupAddon pickup)
        {
            pickup.TransferItem();
            m_loadedLensObj = lensObj;
            m_loadedLensItemId = lensId;

            lensObj.transform.SetParent(lensSlotAnchor != null ? lensSlotAnchor : transform);
            lensObj.transform.localPosition = Vector3.zero;
            lensObj.transform.localRotation = Quaternion.identity;

            if (lensObj.TryGetComponent<Rigidbody>(out var rb))
            {
                rb.isKinematic = true;
            }

            Debug.Log($"[LensCutterStation] Lens '{lensId}' inserted into cutter.");
        }

        private bool IsFrameItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();
            if (id.StartsWith("glasses_") || id == "glasses_assembled") return false;
            return id.Contains("frame") || id.Contains("plastic") || id.Contains("metal") || id.Contains("acetate");
        }

        private bool IsLensItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return false;
            string id = itemId.ToLowerInvariant();
            if (id.StartsWith("glasses_") || id == "glasses_assembled") return false;
            return id.Contains("lens") || id.Contains("clear") || id.Contains("blue") || id.Contains("photochromic");
        }

        #endregion

        #region Minigame Session Management

        /// <summary>
        /// Spawns the LensCutterSession controller and binds event callbacks.
        /// </summary>
        private void StartCuttingSession()
        {
            var sessionObj = new GameObject("ActiveLensCutterSession");
            var session = sessionObj.AddComponent<LensCutterSession>();

            session.Initialize(
                config,
                m_loadedFrameItemId,
                m_loadedLensItemId,
                prescriptionValue: 0f, //TODO: add actual prescription value from the EyeTestStation
                isPerfectFit: false, //TODO: add actual perfect fit value from the EyeTestStation
                machineTier: machineTier,
                onSwitchToMinigameInputMap,
                onSwitchToPlayerInputMap,
                onMinigameSecondaryActionPressed,
                onMinigameSecondaryActionReleased,
                onMinigameCancelPressed
            );

            LensCutterSession.OnCuttingCompleted += HandleCuttingCompleted;
            LensCutterSession.OnLensShattered += HandleLensShattered;
            LensCutterSession.OnSessionCancelled += HandleSessionCancelled;

            if (cutStartSoundDef != null)
                CoreDirector.RequestAudio(cutStartSoundDef).Play();

            FireMinigameStarted();
            session.StartSession();
        }

        private void HandleCuttingCompleted(GlassesItemData glassesData)
        {
            UnbindSessionEvents();

            // Destroy the raw materials
            if (m_loadedFrameObj != null) Destroy(m_loadedFrameObj);
            if (m_loadedLensObj != null) Destroy(m_loadedLensObj);

            m_loadedFrameObj = null;
            m_loadedFrameItemId = null;
            m_loadedLensObj = null;
            m_loadedLensItemId = null;

            // Spawn finished assembled glasses
            Transform spawnAnchor = outputSlotAnchor != null ? outputSlotAnchor : transform;
            if (defaultGlassesPrefab != null)
            {
                m_finishedGlassesObj = Instantiate(defaultGlassesPrefab, spawnAnchor.position, spawnAnchor.rotation);
            }
            else
            {
                // Fallback procedural GameObject if no prefab assigned in inspector
                m_finishedGlassesObj = new GameObject($"Glasses_{glassesData.FrameItemId}_{glassesData.LensItemId}");
                m_finishedGlassesObj.transform.SetPositionAndRotation(spawnAnchor.position, spawnAnchor.rotation);
            }

            var glassesItem = m_finishedGlassesObj.GetComponent<GlassesItem>();
            if (glassesItem == null)
            {
                glassesItem = m_finishedGlassesObj.AddComponent<GlassesItem>();
            }
            glassesItem.Initialize(glassesData);

            if (assemblyCompleteSoundDef != null)
                CoreDirector.RequestAudio(assemblyCompleteSoundDef).Play();

            CompleteInteraction(true);
            Debug.Log($"[LensCutterStation] Glasses assembled successfully and placed in output tray.");
        }

        private void HandleLensShattered()
        {
            UnbindSessionEvents();

            // Raw lens is destroyed upon shatter
            if (m_loadedLensObj != null) Destroy(m_loadedLensObj);
            m_loadedLensObj = null;
            m_loadedLensItemId = null;

            if (shatterSoundDef != null)
                CoreDirector.RequestAudio(shatterSoundDef).Play();

            CompleteInteraction(false);
            Debug.LogWarning("[LensCutterStation] Lens shattered due to excess thermal stress! Player must fetch a new lens.");
        }

        private void HandleSessionCancelled()
        {
            UnbindSessionEvents();
            CompleteInteraction(false);
        }

        private void UnbindSessionEvents()
        {
            LensCutterSession.OnCuttingCompleted -= HandleCuttingCompleted;
            LensCutterSession.OnLensShattered -= HandleLensShattered;
            LensCutterSession.OnSessionCancelled -= HandleSessionCancelled;
        }

        #endregion
    }
}
