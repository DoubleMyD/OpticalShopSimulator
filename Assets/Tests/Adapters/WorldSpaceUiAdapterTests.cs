using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Stations.CustomerDesk;
using NUnit.Framework;
using OpticalShop.Application.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class WorldSpaceUiAdapterTests
    {
        private const string DeskRequestDisplayUxmlPath = "Assets/UI/UXML/Stations/DeskStation/DeskRequestDisplay.uxml";
        private const string CustomerBillboardRootUxmlPath = "Assets/UI/UXML/Billboard/CustomerBillboardRoot.uxml";

        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private static void AssertAllDescendantsIgnorePicking(VisualElement element)
        {
            Assert.AreEqual(
                PickingMode.Ignore,
                element.pickingMode,
                $"Expected PickingMode.Ignore on element '{element.name}' ({element.GetType().Name}).");

            for (int i = 0; i < element.hierarchy.childCount; i++)
            {
                AssertAllDescendantsIgnorePicking(element.hierarchy[i]);
            }
        }

        [Test]
        public void Given_DeskRequestDisplayUxml_When_BoundAndRendered_Then_PreservesIgnorePickingDeclarativeSlotsAndEmptyState()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(DeskRequestDisplayUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {DeskRequestDisplayUxmlPath}");

            VisualElement root = visualTree.Instantiate();
            string[] requiredNames =
            {
                "desk_panel_root",
                "header_container",
                "request_type_label",
                "status_badge",
                "details_container",
                "primary_detail_label",
                "item_list",
                "action_container",
                "action_button",
                "desk_empty_state",
                "desk_empty_title",
                "desk_empty_body"
            };
            foreach (string name in requiredNames)
            {
                Assert.IsNotNull(root.Q<VisualElement>(name), $"Missing required element '{name}' in DeskRequestDisplay.uxml.");
            }

            var go = new GameObject("DeskRequestDisplayViewTest");
            _createdObjects.Add(go);
            var view = go.AddComponent<DeskRequestDisplayView>();
            view.BindVisualTree(root);

            var actionBtn = root.Q<Button>("action_button");
            Assert.IsNotNull(actionBtn);
            Assert.IsFalse(actionBtn.focusable, "DeskRequestDisplay action_button must not be focusable.");

            var itemList = root.Q<VisualElement>("item_list");
            int initialChildCount = itemList.childCount;
            var emptyState = root.Q<VisualElement>("desk_empty_state");
            Assert.IsFalse(emptyState.ClassListContains(UIConstants.HiddenClass));

            // Clear preserves declarative pre-authored child slots
            view.ClearItemList();
            Assert.AreEqual(initialChildCount, itemList.childCount);
            Assert.AreEqual(0, view.ActiveItemCount);
            Assert.IsFalse(emptyState.ClassListContains(UIConstants.HiddenClass));

            // Bind declarative slot 0 without adding procedural children
            view.AddItemToView("frame_plastic_square", isCollected: true, displayNameOverride: "Classic Plastic Frame");
            Assert.AreEqual(initialChildCount, itemList.childCount);
            Assert.AreEqual(1, view.ActiveItemCount);
            Assert.IsTrue(emptyState.ClassListContains(UIConstants.HiddenClass));

            var row0 = root.Q<VisualElement>("desk_item_row_0");
            var label0 = root.Q<Label>("desk_item_label_0");
            var check0 = root.Q<Label>("desk_item_check_0");
            Assert.IsFalse(row0.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(string.Format(UiStringKeys.StationDeskItemCollectedFormat, "Classic Plastic Frame"), label0.text);
            Assert.IsTrue(label0.ClassListContains("desk-item-label--collected"));
            Assert.IsFalse(check0.ClassListContains(UIConstants.HiddenClass));

            // Status badge & action button toggle .is-hidden cleanly
            var statusBadge = root.Q<Label>("status_badge");
            view.SetStatusBadge("1/1", true);
            Assert.IsFalse(statusBadge.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual("1/1", statusBadge.text);
            Assert.IsTrue(statusBadge.ClassListContains("desk-status-badge--complete"));
            view.SetStatusBadge(string.Empty, false);
            Assert.IsTrue(statusBadge.ClassListContains(UIConstants.HiddenClass));

            view.SetActionButton("Open Register", true);
            Assert.IsFalse(actionBtn.ClassListContains(UIConstants.HiddenClass));
            view.SetActionButton(string.Empty, false);
            Assert.IsTrue(actionBtn.ClassListContains(UIConstants.HiddenClass));

            AssertAllDescendantsIgnorePicking(root);
        }

        [Test]
        public void Given_CustomerBillboardRootUxml_When_BoundToPatienceAndRequestViews_Then_ResolvesDeclarativeTemplatesWithNotchesAndNoPercentReadout()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(CustomerBillboardRootUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {CustomerBillboardRootUxmlPath}");

            VisualElement root = visualTree.Instantiate();
            string[] requiredNames =
            {
                "billboard_main_container",
                "patience_bar_instance",
                "request_info_instance",
                "bbRoot",
                "patiencebar",
                "patience_notch_33",
                "patience_notch_66",
                "billboard_service_badge",
                "billboard_service_glyph",
                "billboard_mood_badge",
                "billboard_mood_glyph",
                "billboard_root",
                "request_container",
                "service_label",
                "detail_label",
                "request_service_tag"
            };
            foreach (string name in requiredNames)
            {
                Assert.IsNotNull(root.Q<VisualElement>(name), $"Missing required element '{name}' in CustomerBillboardRoot.uxml.");
            }

            // PatienceBarView: no bare % readout, semantic fill + mood + service badges
            var patienceView = new PatienceBarView(root);
            var bar = root.Q<ProgressBar>("patiencebar");
            var fill = bar.Q(className: ProgressBar.progressUssClassName);
            var moodBadge = root.Q<VisualElement>("billboard_mood_badge");
            var moodGlyph = root.Q<Label>("billboard_mood_glyph");
            var serviceBadge = root.Q<VisualElement>("billboard_service_badge");
            var serviceGlyph = root.Q<Label>("billboard_service_glyph");

            patienceView.UpdateVisuals(80f, 100f);
            Assert.AreEqual(string.Empty, bar.title);
            Assert.IsFalse(patienceView.IsCriticalPatience);
            Assert.IsTrue(fill.ClassListContains(UIConstants.BbSuccess));
            Assert.IsTrue(moodBadge.ClassListContains("bb-mood--calm"));
            Assert.AreEqual(UiStringKeys.BillboardMoodGlyphCalm, moodGlyph.text);

            patienceView.UpdateVisuals(50f, 100f);
            Assert.AreEqual(string.Empty, bar.title);
            Assert.IsFalse(patienceView.IsCriticalPatience);
            Assert.IsTrue(fill.ClassListContains(UIConstants.BbWarning));
            Assert.IsTrue(moodBadge.ClassListContains("bb-mood--hurried"));
            Assert.AreEqual(UiStringKeys.BillboardMoodGlyphHurried, moodGlyph.text);

            patienceView.UpdateVisuals(20f, 100f);
            Assert.AreEqual(string.Empty, bar.title);
            Assert.IsTrue(patienceView.IsCriticalPatience);
            Assert.IsTrue(fill.ClassListContains(UIConstants.BbDanger));
            Assert.IsTrue(moodBadge.ClassListContains("bb-mood--critical"));
            Assert.AreEqual(UiStringKeys.BillboardMoodGlyphCritical, moodGlyph.text);

            patienceView.UpdateServiceBadge(RequestType.RepairJob, isAtCheckout: false);
            Assert.IsTrue(serviceBadge.ClassListContains("bb-service--repair"));
            Assert.AreEqual(UiStringKeys.BillboardServiceTagRepair, serviceGlyph.text);

            patienceView.UpdateServiceBadge(RequestType.FrameSale, isAtCheckout: true);
            Assert.IsTrue(serviceBadge.ClassListContains("bb-service--checkout"));
            Assert.AreEqual(UiStringKeys.BillboardServiceTagCheckout, serviceGlyph.text);

            // RequestInfoPanel: binds declarative labels with zero procedural children
            var reqContainer = root.Q<VisualElement>("request_container");
            int initialReqChildren = reqContainer.childCount;
            var go = new GameObject("RequestInfoPanelTest");
            _createdObjects.Add(go);
            go.AddComponent<UIDocument>();
            var billboardRoot = go.AddComponent<CustomerBillboardRoot>();
            billboardRoot.BindVisualTree(root);
            var requestPanel = go.AddComponent<RequestInfoPanel>();
            requestPanel.BindVisualTree(root);

            var opticalReq = CustomerRequest.CreateFrameSale("frame_plastic_square", "lens_clear", default, default);
            opticalReq.ExpectedRevenue = 95f;
            requestPanel.ApplyDisplay(opticalReq, CustomerLifecycleStage.AtStation);

            Assert.AreEqual(initialReqChildren, reqContainer.childCount);
            Assert.AreEqual(UiStringKeys.CustomerServiceOptical, root.Q<Label>("service_label").text);
            Assert.AreEqual(string.Format(UiStringKeys.CustomerStatusStockAvailableFormat, 95f), root.Q<Label>("detail_label").text);
            Assert.AreEqual(UiStringKeys.BillboardServiceTagOptical, root.Q<Label>("request_service_tag").text);

            // Distance scaling, fade curve, dialogue suppression, and stagger helpers
            Assert.AreEqual(0.85f, CustomerBillboardRoot.ComputeDistanceScale(1.0f), 0.001f);
            Assert.AreEqual(1.20f, CustomerBillboardRoot.ComputeDistanceScale(6.0f), 0.001f);
            Assert.Greater(CustomerBillboardRoot.ComputeDistanceScale(3.5f), 0.85f);
            Assert.Less(CustomerBillboardRoot.ComputeDistanceScale(3.5f), 1.20f);

            Assert.AreEqual(0f, CustomerBillboardRoot.ComputeDistanceOpacity(0.5f, false, false, false), 0.001f);
            Assert.AreEqual(0f, CustomerBillboardRoot.ComputeDistanceOpacity(9.5f, false, false, false), 0.001f);
            Assert.AreEqual(0f, CustomerBillboardRoot.ComputeDistanceOpacity(2.5f, true, false, false), 0.001f);
            Assert.AreEqual(1.0f, CustomerBillboardRoot.ComputeDistanceOpacity(3.5f, false, false, false), 0.001f);
            Assert.AreEqual(0.85f, CustomerBillboardRoot.ComputeDistanceOpacity(3.5f, false, true, false), 0.001f);
            Assert.AreEqual(1.0f, CustomerBillboardRoot.ComputeDistanceOpacity(3.5f, false, true, true), 0.001f);
            Assert.AreEqual(0.65f, CustomerBillboardRoot.ComputeDistanceOpacity(7.25f, false, false, false), 0.01f);

            Assert.AreEqual(0.00f, CustomerBillboardRoot.ComputeStaggerYOffset(0), 0.001f);
            Assert.AreEqual(0.18f, CustomerBillboardRoot.ComputeStaggerYOffset(1), 0.001f);
            Assert.AreEqual(0.36f, CustomerBillboardRoot.ComputeStaggerYOffset(2), 0.001f);

            AssertAllDescendantsIgnorePicking(root);
        }

        [Test]
        public void Given_Wave5UiStringKeys_When_CheckedInAllEntries_Then_AllRegistered()
        {
            string[] keys =
            {
                nameof(UiStringKeys.StationDeskItemCollectedFormat),
                nameof(UiStringKeys.StationDeskEmptyTitle),
                nameof(UiStringKeys.StationDeskEmptyBody),
                nameof(UiStringKeys.StationDeskNoItemsRequired),
                nameof(UiStringKeys.BillboardServiceTagOptical),
                nameof(UiStringKeys.BillboardServiceTagRepair),
                nameof(UiStringKeys.BillboardServiceTagCheckout),
                nameof(UiStringKeys.BillboardMoodGlyphCalm),
                nameof(UiStringKeys.BillboardMoodGlyphHurried),
                nameof(UiStringKeys.BillboardMoodGlyphCritical)
            };

            foreach (string key in keys)
            {
                Assert.IsTrue(
                    UiStringKeys.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value),
                    $"UiStringKeys.AllEntries missing or empty key '{key}'.");
            }
        }
    }
}
