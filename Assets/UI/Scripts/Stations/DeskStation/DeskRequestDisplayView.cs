using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    public class DeskRequestDisplayView : MonoBehaviour
    {
        [Header("Panel References")]
        [SerializeField] private Transform displayAnchor;
        [SerializeField] private GameObject deskPanelPrefab;

        public event Action ActionButtonClicked;

        private GameObject m_panelObject;
        private UIDocument m_uiDocument;
        private VisualElement m_root;

        private Label m_typeLabel;
        private Label m_statusBadge;
        private Label m_primaryDetailLabel;
        private Button m_actionButton;
        private VisualElement m_itemList;

        private void Awake()
        {
            if (displayAnchor == null) displayAnchor = transform;
        }

        #region UI Lifecycle & Data Rendering

        public void Show()
        {
            if (m_panelObject != null)
            {
                m_panelObject.SetActive(true);

                // Re-bind VisualElement references from the newly rebuilt UI Toolkit tree
                if (m_panelObject.TryGetComponent(out m_uiDocument))
                {
                    m_root = m_uiDocument.rootVisualElement;
                    BindUIElements();
                }
                return;
            }

            if (deskPanelPrefab == null)
            {
                Debug.LogError("[DeskRequestDisplayView] Missing deskPanelPrefab reference!", this);
                return;
            }

            m_panelObject = Instantiate(deskPanelPrefab, displayAnchor.position, displayAnchor.rotation, displayAnchor);

            if (m_panelObject.TryGetComponent(out m_uiDocument))
            {
                m_root = m_uiDocument.rootVisualElement;
                BindUIElements();
            }
            else
            {
                Debug.LogError("[DeskRequestDisplayView] Instantiated prefab is missing a UIDocument component!");
            }
        }

        public void Hide()
        {
            if (m_panelObject != null)
            {
                m_panelObject.SetActive(false);
            }
        }

        public void SetTypeLabel(string text)
        {
            if (m_typeLabel != null) m_typeLabel.text = text;
        }

        public void SetStatusBadge(string text, bool visible)
        {
            if (m_statusBadge != null)
            {
                m_statusBadge.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                m_statusBadge.text = text;
            }
        }

        public void SetPrimaryDetailLabel(string text)
        {
            if (m_primaryDetailLabel != null) m_primaryDetailLabel.text = text;
        }

        public void SetActionButton(string text, bool visible)
        {
            if (m_actionButton != null)
            {
                m_actionButton.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                m_actionButton.text = text;
            }
        }

        private void BindUIElements()
        {
            if (m_root == null) return;

            m_typeLabel = m_root.Q<Label>("request_type_label");
            m_statusBadge = m_root.Q<Label>("status_badge");
            m_primaryDetailLabel = m_root.Q<Label>("primary_detail_label");
            m_itemList = m_root.Q<VisualElement>("item_list");

            // Cleanly unbind to prevent memory leaks if re-initialized
            if (m_actionButton != null)
            {
                m_actionButton.clicked -= OnActionButtonClicked;
            }

            m_actionButton = m_root.Q<Button>("action_button");

            if (m_actionButton != null)
            {
                m_actionButton.clicked += OnActionButtonClicked;
            }
            else
            {
                Debug.LogWarning("[UI View] 'action_button' not found in UXML hierarchy!");
            }
        }

        private void OnActionButtonClicked()
        {
            ActionButtonClicked?.Invoke();
        }

        public void ClearItemList()
        {
            if (m_itemList != null)
                m_itemList.Clear();
        }

        public void AddItemToView(string itemId, bool isCollected)
        {
            if (m_itemList == null || EconomyManager.Instance == null) return;

            var entry = EconomyManager.Instance.GetCatalogEntry(itemId);
            if (entry == null) return;

            var row = new VisualElement();
            row.AddToClassList("desk-item-row");

            var icon = new VisualElement();
            icon.AddToClassList("desk-item-icon");
            if (entry.uiSprite != null)
                icon.style.backgroundImage = new StyleBackground(entry.uiSprite);

            var label = new Label(isCollected ? $"{entry.displayName} (Collected)" : entry.displayName);
            label.AddToClassList("desk-item-label");
            if (isCollected)
                label.AddToClassList("desk-item-label--collected");

            row.Add(icon);
            row.Add(label);
            m_itemList.Add(row);
        }

        #endregion
    }
}