using Blocks.Gameplay.Customers;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>World-space panel that appears when BowlComponent has an active request. Shows request data + bowl collection status.</summary>
    public class DeskRequestDisplay : MonoBehaviour
    {
        [Header("Panel References")]
        [SerializeField] private Transform displayAnchor;
        [SerializeField] private GameObject deskPanelPrefab; // World-Space Prefab containing UIDocument

        private BowlComponent m_bowl;
        private GameObject m_panelObject;
        private VisualElement m_root;

        // Visual Elements
        private Label m_typeLabel;
        private Label m_statusBadge;
        private Label m_primaryDetailLabel;
        private VisualElement m_itemList;
        private Button m_actionButton;

        void Start()
        {
            m_bowl = GetComponent<BowlComponent>();

            if (m_bowl != null)
            {
                m_bowl.CompletePurchase += OnBowlCompletePurchase;
            }

            if (displayAnchor == null) displayAnchor = transform;
        }

        void OnDestroy()
        {
            if (m_bowl != null)
            {
                m_bowl.CompletePurchase -= OnBowlCompletePurchase;
            }
        }

        void OnBowlCompletePurchase()
        {
            if (m_bowl != null) m_bowl.ProcessAutoComplete();
        }

        public void OnCustomerArrived()
        {
            if (m_bowl == null || !m_bowl.IsBusy) return;
            ShowPanel(m_bowl.ActiveRequest);
        }

        public void OnCustomerDeparted() => HidePanel();

        void ShowPanel(CustomerRequest request)
        {
            m_panelObject = CreatePanelUI(request);
            if (m_panelObject == null) return;

            m_root = FindRootVisualElement(m_panelObject);
            BindUIElements();
            PopulatePanelData(request);
        }

        void HidePanel()
        {
            if (m_panelObject != null)
            {
                m_panelObject.SetActive(false);
                Destroy(m_panelObject, 0.1f);
                m_panelObject = null;
                m_root = null;
            }
        }

        private GameObject CreatePanelUI(CustomerRequest request)
        {
            if (deskPanelPrefab == null)
            {
                Debug.LogError("[DeskRequestDisplay] Missing deskPanelPrefab reference!", this);
                return null;
            }

            return Instantiate(deskPanelPrefab, displayAnchor.position, displayAnchor.rotation, displayAnchor);
        }

        private VisualElement FindRootVisualElement(GameObject go)
        {
            if (go.TryGetComponent<UIDocument>(out var uiDoc))
            {
                return uiDoc.rootVisualElement;
            }
            return null;
        }

        private void BindUIElements()
        {
            if (m_root == null) return;

            m_typeLabel = m_root.Q<Label>("request_type_label");
            m_statusBadge = m_root.Q<Label>("status_badge");
            m_primaryDetailLabel = m_root.Q<Label>("primary_detail_label");
            m_itemList = m_root.Q<VisualElement>("item_list");
            m_actionButton = m_root.Q<Button>("action_button");
        }

        void PopulatePanelData(CustomerRequest request)
        {
            if (m_root == null) return;

            int collected = m_bowl != null ? m_bowl.CollectedCount : 0;
            int total = request.Type switch
            {
                RequestType.FrameSale => 2,
                RequestType.AccessoryPurchase => 1,
                _ => 0
            };

            // Set Title Header
            if (m_typeLabel != null)
            {
                m_typeLabel.text = request.Type switch
                {
                    RequestType.EyeExam => "Eye Exam",
                    RequestType.FrameSale => "Frame + Lenses",
                    RequestType.RepairJob => "Repair Job",
                    RequestType.AccessoryPurchase => "Accessory",
                    _ => "Unknown"
                };
            }

            // Update Progress/Status Badge
            if (m_statusBadge != null)
            {
                if (total > 0)
                {
                    m_statusBadge.style.display = DisplayStyle.Flex;
                    m_statusBadge.text = $"{collected}/{total}";
                }
                else
                {
                    m_statusBadge.style.display = DisplayStyle.None;
                }
            }

            // Populate specific fields based on request type
            if (m_primaryDetailLabel != null)
            {
                m_primaryDetailLabel.text = request.Type switch
                {
                    RequestType.EyeExam => $"Target Prescription: {-request.TargetPrescriptionValue:F1}D",
                    RequestType.RepairJob => $"Repair Fee: {request.ExpectedRevenue:C}",
                    _ => request.HasAllStock ? "All Items Available" : "Check Stock Shelves"
                };
            }

            // Configure Action Button
            if (m_actionButton != null)
            {
                switch (request.Type)
                {
                    case RequestType.EyeExam:
                        m_actionButton.style.display = DisplayStyle.Flex;
                        m_actionButton.text = "Go to Exam Chair";
                        break;
                    case RequestType.RepairJob:
                        m_actionButton.style.display = DisplayStyle.Flex;
                        m_actionButton.text = "Go to Repair Bench";
                        break;
                    default:
                        m_actionButton.style.display = DisplayStyle.None;
                        break;
                }
            }
        }
    }
}