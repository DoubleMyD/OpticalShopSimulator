using Blocks.Gameplay.Economy;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    public class DeskRequestDisplayView : MonoBehaviour
    {
        public const int MaxItemSlots = 3;
        public const float MinVisibleDistance = 0.6f;
        public const float FadeStartDistance = 3.2f;
        public const float MaxVisibleDistance = 5.0f;

        private const string CollectedLabelClass = "desk-item-label--collected";
        private const string StatusCompleteClass = "desk-status-badge--complete";

        [Header("Panel References")]
        [SerializeField] private Transform displayAnchor;
        [SerializeField] private GameObject deskPanelPrefab;

        private GameObject m_panelObject;
        private UIDocument m_uiDocument;
        private VisualElement m_root;

        private Label m_typeLabel;
        private Label m_statusBadge;
        private Label m_primaryDetailLabel;
        private VisualElement m_itemList;
        private VisualElement m_emptyStateContainer;
        private Label m_emptyTitleLabel;
        private Label m_emptyBodyLabel;
        private VisualElement m_actionContainer;
        private Button m_actionButton;

        private readonly VisualElement[] m_itemRows = new VisualElement[MaxItemSlots];
        private readonly VisualElement[] m_itemIcons = new VisualElement[MaxItemSlots];
        private readonly Image[] m_itemIconImages = new Image[MaxItemSlots];
        private readonly Label[] m_itemLabels = new Label[MaxItemSlots];
        private readonly Label[] m_itemChecks = new Label[MaxItemSlots];
        private UiItemIconResolver m_iconResolverOverride;
        private int m_activeItemCount;
        private bool m_isShown;

        public int ActiveItemCount => m_activeItemCount;

        public void SetIconResolver(UiItemIconResolver iconResolver)
        {
            m_iconResolverOverride = iconResolver;
        }

        private UiItemIconResolver ResolveIconResolver()
        {
            return m_iconResolverOverride ?? GameCompositionRoot.Instance?.ItemIconResolver;
        }

        private void Awake()
        {
            if (displayAnchor == null) displayAnchor = transform;
        }

        private void LateUpdate()
        {
            if (!m_isShown || m_root == null) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Transform targetTransform = m_panelObject != null ? m_panelObject.transform : transform;
            float distance = Vector3.Distance(cam.transform.position, targetTransform.position);
            float opacity;

            if (distance < MinVisibleDistance || distance > MaxVisibleDistance)
            {
                opacity = 0f;
            }
            else if (distance <= FadeStartDistance)
            {
                opacity = 1.0f;
            }
            else
            {
                float t = Mathf.InverseLerp(FadeStartDistance, MaxVisibleDistance, distance);
                opacity = Mathf.Lerp(1.0f, 0f, t);
            }

            m_root.style.opacity = opacity;
            m_root.EnableInClassList(UIConstants.InvisibleClass, opacity <= 0.001f);
        }

        #region UI Lifecycle & Data Rendering

        public void Show()
        {
            if (m_panelObject == null && deskPanelPrefab != null)
            {
                m_panelObject = Instantiate(deskPanelPrefab, displayAnchor.position, displayAnchor.rotation, displayAnchor);
                if (m_panelObject.TryGetComponent(out m_uiDocument))
                {
                    BindVisualTree(m_uiDocument.rootVisualElement);
                }
            }

            m_isShown = true;
            m_root?.RemoveFromClassList(UIConstants.HiddenClass);
            m_root?.RemoveFromClassList(UIConstants.InvisibleClass);
            if (m_root != null && Camera.main == null)
            {
                m_root.style.opacity = 1.0f;
            }
        }

        public void Hide()
        {
            m_isShown = false;
            m_root?.AddToClassList(UIConstants.HiddenClass);
        }

        public void SetTypeLabel(string text)
        {
            if (m_typeLabel != null) m_typeLabel.text = text ?? string.Empty;
        }

        public void SetStatusBadge(string text, bool visible)
        {
            if (m_statusBadge == null) return;

            m_statusBadge.EnableInClassList(UIConstants.HiddenClass, !visible);
            m_statusBadge.text = text ?? string.Empty;

            bool isComplete = visible && !string.IsNullOrEmpty(text) && (text == "1/1" || text.StartsWith("1/1"));
            m_statusBadge.EnableInClassList(StatusCompleteClass, isComplete);
        }

        public void SetPrimaryDetailLabel(string text)
        {
            if (m_primaryDetailLabel != null) m_primaryDetailLabel.text = text ?? string.Empty;
        }

        public void SetActionButton(string text, bool visible)
        {
            m_actionContainer?.EnableInClassList(UIConstants.HiddenClass, !visible);
            if (m_actionButton != null)
            {
                m_actionButton.EnableInClassList(UIConstants.HiddenClass, !visible);
                m_actionButton.text = text ?? string.Empty;
            }
        }

        public void SetEmptyState(string title, string body)
        {
            if (m_emptyTitleLabel != null)
                m_emptyTitleLabel.text = title ?? string.Empty;

            if (m_emptyBodyLabel != null)
                m_emptyBodyLabel.text = body ?? string.Empty;
        }

        public void BindVisualTree(VisualElement root)
        {
            m_root = root;
            if (m_root == null) return;

            m_typeLabel = m_root.Q<Label>("request_type_label");
            m_statusBadge = m_root.Q<Label>("status_badge");
            m_primaryDetailLabel = m_root.Q<Label>("primary_detail_label");
            m_itemList = m_root.Q<VisualElement>("item_list");
            m_emptyStateContainer = m_root.Q<VisualElement>("desk_empty_state");
            m_emptyTitleLabel = m_root.Q<Label>("desk_empty_title");
            m_emptyBodyLabel = m_root.Q<Label>("desk_empty_body");
            m_actionContainer = m_root.Q<VisualElement>("action_container");
            m_actionButton = m_root.Q<Button>("action_button");

            for (int i = 0; i < MaxItemSlots; i++)
            {
                m_itemRows[i] = m_root.Q<VisualElement>($"desk_item_row_{i}");
                m_itemIcons[i] = m_root.Q<VisualElement>($"desk_item_icon_{i}");
                m_itemIconImages[i] = m_root.Q<Image>($"desk_item_icon_img_{i}");
                m_itemLabels[i] = m_root.Q<Label>($"desk_item_label_{i}");
                m_itemChecks[i] = m_root.Q<Label>($"desk_item_check_{i}");
            }

            if (m_actionButton != null)
            {
                // World-space desk panel is strictly informational; counter [E] interaction is owned by CustomerDeskStation.
                m_actionButton.focusable = false;
            }
            else
            {
                Debug.LogWarning("[UI View] 'action_button' not found in UXML hierarchy!");
            }

            EnforceIgnorePickingRecursive(m_root);
            ClearItemList();
        }

        private static void EnforceIgnorePickingRecursive(VisualElement element)
        {
            if (element == null) return;

            element.pickingMode = PickingMode.Ignore;
            int childCount = element.hierarchy.childCount;
            for (int i = 0; i < childCount; i++)
            {
                EnforceIgnorePickingRecursive(element.hierarchy[i]);
            }
        }

        public void ClearItemList()
        {
            m_activeItemCount = 0;

            for (int i = 0; i < MaxItemSlots; i++)
            {
                m_itemRows[i]?.AddToClassList(UIConstants.HiddenClass);

                if (m_itemIconImages[i] != null)
                    m_itemIconImages[i].sprite = null;

                if (m_itemLabels[i] != null)
                {
                    m_itemLabels[i].text = string.Empty;
                    m_itemLabels[i].RemoveFromClassList(CollectedLabelClass);
                }

                m_itemChecks[i]?.AddToClassList(UIConstants.HiddenClass);
            }

            SetEmptyState(UiStringKeys.StationDeskEmptyTitle, UiStringKeys.StationDeskEmptyBody);
            m_emptyStateContainer?.RemoveFromClassList(UIConstants.HiddenClass);
        }

        public void AddItemToView(string itemId, bool isCollected, string displayNameOverride = null, string iconKeyOverride = null)
        {
            if (m_itemList == null || m_activeItemCount >= MaxItemSlots) return;

            string displayName = displayNameOverride;
            SGlassesItemDefinition stationEntry = null;

            if (string.IsNullOrEmpty(displayName))
            {
                var catalogProvider = GameCompositionRoot.Instance?.CatalogProvider;
                if (catalogProvider != null && catalogProvider.TryGetItem(itemId, out var domainItem) && !string.IsNullOrEmpty(domainItem.DisplayName))
                {
                    displayName = domainItem.DisplayName;
                }
                else if (CatalogRegistry.TryGetItem(itemId, out var defaultItem) && !string.IsNullOrEmpty(defaultItem.DisplayName))
                {
                    displayName = defaultItem.DisplayName;
                }
                else
                {
                    var stationCatalog = GameCompositionRoot.Instance?.StationCatalog;
                    stationEntry = stationCatalog?.GetEntry(itemId);
                    if (stationEntry == null) return;
                    displayName = stationEntry.displayName;
                }
            }

            string iconKey = !string.IsNullOrEmpty(iconKeyOverride) ? iconKeyOverride : itemId;
            var resolver = ResolveIconResolver();
            Sprite uiSprite = resolver != null
                ? resolver.Resolve(iconKey)
                : stationEntry?.uiSprite;

            int slot = m_activeItemCount++;
            VisualElement row = m_itemRows[slot];
            Image iconImg = m_itemIconImages[slot];
            Label label = m_itemLabels[slot];
            Label check = m_itemChecks[slot];

            if (row == null || label == null) return;

            if (iconImg != null)
            {
                iconImg.sprite = uiSprite;
            }

            label.text = isCollected
                ? string.Format(UiStringKeys.StationDeskItemCollectedFormat, displayName)
                : displayName;
            label.EnableInClassList(CollectedLabelClass, isCollected);
            check?.EnableInClassList(UIConstants.HiddenClass, !isCollected);

            row.RemoveFromClassList(UIConstants.HiddenClass);
            m_emptyStateContainer?.AddToClassList(UIConstants.HiddenClass);
        }

        #endregion
    }
}
