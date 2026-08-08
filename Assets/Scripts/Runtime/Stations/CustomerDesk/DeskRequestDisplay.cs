using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>World-space panel that appears when player focuses the CustomerDeskStation. Shows ActiveRequest data + bowl collection status.</summary>
    public class DeskRequestDisplay : MonoBehaviour
    {
        [Header("Panel Settings")]
        [SerializeField] Transform displayAnchor;
        [SerializeField] float panelWidth = 256f;

        private BowlComponent m_bowl;
        private GameObject m_panelObject;
        private VisualElement m_root;
        bool m_isVisible = false;

        void Start()
        {
            m_bowl = GetComponent<BowlComponent>();

            var addon = InteractionAddon.Instance;
            if (addon != null)
            {
                addon.OnFocusEnter.AddListener(OnFocusEnter);
                addon.OnFocusExit.AddListener(OnFocusExit);
            }

            // Subscribe to auto-purchase completion event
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

            var addon = InteractionAddon.Instance;
            if (addon != null)
            {
                addon.OnFocusEnter.RemoveListener(OnFocusEnter);
                addon.OnFocusExit.RemoveListener(OnFocusExit);
            }
        }

        void OnBowlCompletePurchase()
        {
            if (m_bowl != null) m_bowl.ProcessAutoComplete();
        }

        void OnFocusEnter(string promptText)
        {
            if (m_bowl == null || m_bowl.ActiveRequest == null) return;
            ShowPanel(m_bowl.ActiveRequest);
        }

        void OnFocusExit() => HidePanel();

        void ShowPanel(CustomerRequest request)
        {
            m_panelObject = CreatePanelUI(request);
            m_root = FindRootVisualElement(m_panelObject);
            PopulatePanelData(request);
            m_isVisible = true;
        }

        void HidePanel()
        {
            if (m_panelObject != null)
            {
                m_panelObject.SetActive(false);
                Destroy(m_panelObject, 0.5f);
                m_panelObject = null;
            }
            m_isVisible = false;
        }

        void PopulatePanelData(CustomerRequest request)
        {
            if (m_root == null) return;

            BowlComponent bowl = GetComponent<BowlComponent>();

            string typeLabel = request.Type switch
            {
                RequestType.EyeExam => "Eye Exam",
                RequestType.FrameSale => "Frame + Lenses",
                RequestType.RepairJob => "Repair Job",
                RequestType.AccessoryPurchase => "Accessory",
                _ => "Unknown"
            };

            int collected = bowl != null ? bowl.CollectedCount : 0;
            int total = request.Type switch
            {
                RequestType.FrameSale => 2,
                RequestType.AccessoryPurchase => 1,
                _ => 0
            };

            // Data source for the panel:
            // | FrameSale | frameName + lensName via catalog, HasAllStock, bowl status per item |
            // | Accessory | itemName via catalog, HasAllStock, bowl status |
            // | EyeExam | target prescription value, "Go to Exam Chair" button |
            // | RepairJob | service label, "Go to Repair Bench" button |
        }

        private GameObject CreatePanelUI(CustomerRequest request) => null;
        private VisualElement FindRootVisualElement(GameObject go) => null;
    }
}
