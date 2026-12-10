using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.Placement;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    public class DeskTransactionManager : MonoBehaviour
    {
        [Header("Testing")]
        [SerializeField] private bool allowFreePlacementForTesting = false;

        private const string ASSEMBLED_GLASSES_ID = "glasses_assembled";
        private const float PERFECT_FIT_MULTIPLIER = 1.5f;

        private BowlComponent m_bowl;
        private CustomerRequestFilter m_requestFilter = new();
        private CustomerRequest m_activeRequestData;

        private bool m_hasActiveRequest;
        private bool m_processingPurchase;
        private bool m_purchaseProcessed;
        private bool m_purchaseReadyFired; // deduplicates OnPurchaseReady per-transaction
        public bool HasActiveRequest => m_hasActiveRequest;

        public CustomerRequest ActiveRequest => m_activeRequestData;

        public event System.Action OnPurchaseReady;
        public event System.Action<CustomerRequest> OnRequestActiveChanged;

        public void Initialize(BowlComponent bowl)
        {
            m_bowl = bowl;
            m_bowl.OnItemCollectionChanged += HandleItemChanged;

            if (allowFreePlacementForTesting)
                m_bowl.Receptacle.SetFilter(new OpenPlacementFilter());
            else
                m_bowl.Receptacle.SetFilter(m_requestFilter);
        }

        public void SetActiveRequest(CustomerRequest request)
        {
            if (m_processingPurchase) return;

            // Reset for new customer/transaction
            m_purchaseProcessed = false;
            m_purchaseReadyFired = false;
            m_activeRequestData = request;
            m_hasActiveRequest = true;
            OnRequestActiveChanged?.Invoke(m_activeRequestData);

            if (!allowFreePlacementForTesting)
            {
                m_requestFilter.SetActiveRequest(request);
                m_bowl.Receptacle.SetFilter(m_requestFilter);
            }

            SyncFilterWithExistingBowlItems();
            CheckCompletion();
        }

        public void ClearRequest()
        {
            m_hasActiveRequest = false;
            m_activeRequestData = default;
            m_requestFilter.ClearRequest();
            m_purchaseReadyFired = false;
            // NOTE: m_purchaseProcessed is intentionally preserved so AutoCompleteAfterDelay
            // can still fire CompleteInteraction(true) even after the request clears.
        }

        private void HandleItemChanged(string itemId, bool added)
        {
            if (!allowFreePlacementForTesting)
            {
                if (added) m_requestFilter.MarkItemCollected(itemId);
                else m_requestFilter.UnmarkItemCollected(itemId);
            }
            CheckCompletion();
        }

        private void SyncFilterWithExistingBowlItems()
        {
            foreach (var kvp in m_bowl.CollectedItems)
            {
                if (!allowFreePlacementForTesting)
                {
                    for (int i = 0; i < kvp.Value; i++) m_requestFilter.MarkItemCollected(kvp.Key);
                }
            }
        }

        private void CheckCompletion()
        {
            if (!m_hasActiveRequest || m_processingPurchase) return;

            bool complete = m_activeRequestData.Type switch
            {
                RequestType.FrameSale         => HasCompleteFrameSaleItems(),
                RequestType.AccessoryPurchase => m_bowl.CollectedItems.ContainsKey(m_activeRequestData.AccessoryItemId),
                RequestType.SnellenTest       => m_bowl.CollectedItems.ContainsKey(PrescriptionTicketItem.ITEM_ID),
                _ => false
            };

            if (complete && !m_purchaseReadyFired)
            {
                m_purchaseReadyFired = true;
                OnPurchaseReady?.Invoke();
            }
        }

        private bool HasCompleteFrameSaleItems()
        {
            string expectedId = $"glasses_{m_activeRequestData.FrameItemId}_{m_activeRequestData.LensItemId}";
            if (!m_bowl.CollectedItems.ContainsKey(expectedId) && !m_bowl.CollectedItems.ContainsKey(ASSEMBLED_GLASSES_ID))
                return false;

            var glasses = FindPlacedGlasses();
            float expectedPrescription = m_activeRequestData.ExpectedPrescriptionValue;
            if (glasses != null && Mathf.Abs(glasses.Data.PrescriptionValue - expectedPrescription) > 0.1f)
                return false;

            return true;
        }

        private GlassesItem FindPlacedGlasses()
        {
            foreach (var slot in m_bowl.Receptacle.Slots)
            {
                if (slot.IsOccupied && slot.PlacedObject != null)
                {
                    var glasses = slot.PlacedObject.GetComponent<GlassesItem>();
                    if (glasses == null)
                        glasses = slot.PlacedObject.GetComponentInChildren<GlassesItem>();

                    if (glasses != null) return glasses;
                }
            }
            return null;
        }

        public bool ProcessAutoComplete()
        {
            // Guard: block if another process is running or no customer at desk.
            if (m_processingPurchase || !m_hasActiveRequest) return m_purchaseProcessed;

            m_processingPurchase = true;

            bool handled = m_activeRequestData.Type switch
            {
                RequestType.FrameSale         => ProcessFrameSale(),
                RequestType.AccessoryPurchase => ProcessAccessoryPurchase(),
                RequestType.SnellenTest       => ProcessPrescriptionTicket(),
                _ => false
            };

            if (handled) FinalizeSuccessfulPurchase();
            m_processingPurchase = false;

            return handled;
        }

        private bool ProcessFrameSale()
        {
            GlassesItem placedGlasses = FindPlacedGlasses();
            if (placedGlasses == null) return false;

            float revenue = placedGlasses.Data.CalculatedRetailPrice;
            bool isPerfectFit = placedGlasses.Data.IsPerfectFit;
            float xpMult = isPerfectFit ? PERFECT_FIT_MULTIPLIER : 1.0f;

            if (revenue <= 0f)
            {
                var gcr = GameCompositionRoot.Instance;
                if (gcr == null) return false;
                var pricing = gcr.PricingRepository.GetPricingMatrix();
                revenue = (float)(pricing.GetPrice(m_activeRequestData.FrameItemId) + pricing.GetPrice(m_activeRequestData.LensItemId)) * xpMult;
            }

            ProcessSale(revenue, m_activeRequestData.FrameItemId, isPerfectFit);
            return true;
        }

        private bool ProcessAccessoryPurchase()
        {
            GameCompositionRoot.Instance?.Inventory?.ConsumeFromShelf(m_activeRequestData.AccessoryItemId);
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null) return false;
            float price = (float)gcr.PricingRepository.GetPricingMatrix().GetPrice(m_activeRequestData.AccessoryItemId);

            ProcessSale(price, m_activeRequestData.AccessoryItemId, false);
            return true;
        }

        /// <summary>
        /// Handles the customer picking up their prescription at the desk after the Snellen test.
        /// Revenue was already paid out at the exam chair station; here we just destroy the ticket
        /// so the NPC can depart satisfied.
        /// </summary>
        private bool ProcessPrescriptionTicket()
        {
            // No additional economy transaction — exam chair already awarded money/XP.
            return true;
        }

        /// <summary>09: sale through ProcessSaleTransactionUseCase — wallet credit + RecordSuccessfulSale XP (perfect-fit bonus included).</summary>
        private void ProcessSale(float amount, string itemId, bool isPerfectFit)
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr?.ProcessSaleUseCase == null) return;

            gcr.ProcessSaleUseCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = (decimal)amount,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = itemId,
                IsPerfectFit = isPerfectFit
            });
        }

        private void FinalizeSuccessfulPurchase()
        {
            var consumeCounts = GetRequiredConsumptionCounts();

            foreach (var slot in m_bowl.Receptacle.Slots)
            {
                if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;
                string id = slot.ItemId;

                if (consumeCounts.TryGetValue(id, out int needed) && needed > 0)
                {
                    m_bowl.DestroyItemInSlot(slot);
                    consumeCounts[id]--;
                    continue;
                }

                if (m_activeRequestData.Type == RequestType.FrameSale && (id == ASSEMBLED_GLASSES_ID || id.StartsWith("glasses_")))
                {
                    m_bowl.DestroyItemInSlot(slot);
                }
            }
            m_bowl.ResyncCollectedItems();
        }

        private Dictionary<string, int> GetRequiredConsumptionCounts()
        {
            var counts = new Dictionary<string, int>();
            if (m_activeRequestData.Type == RequestType.FrameSale)
            {
                string assembledId = $"glasses_{m_activeRequestData.FrameItemId}_{m_activeRequestData.LensItemId}";
                counts[m_bowl.CollectedItems.ContainsKey(assembledId) ? assembledId : ASSEMBLED_GLASSES_ID] = 1;
            }
            else if (m_activeRequestData.Type == RequestType.AccessoryPurchase)
            {
                counts[m_activeRequestData.AccessoryItemId] = 1;
            }
            else if (m_activeRequestData.Type == RequestType.SnellenTest)
            {
                counts[PrescriptionTicketItem.ITEM_ID] = 1;
            }
            return counts;
        }
    }
}