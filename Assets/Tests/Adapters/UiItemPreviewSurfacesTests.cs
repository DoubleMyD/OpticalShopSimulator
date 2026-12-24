using System.Collections.Generic;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.CustomerDesk.UI;
using Blocks.Gameplay.UI.BoxInterface;
using NUnit.Framework;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    [TestFixture]
    public class UiItemPreviewSurfacesTests
    {
        private const string IconCatalogPath = "Assets/Data/UI/UiItemIconCatalog.asset";
        private const string DeskRequestDisplayUxmlPath = "Assets/UI/UXML/Stations/DeskStation/DeskRequestDisplay.uxml";
        private const string DeliveryBoxHudUxmlPath = "Assets/UI/UXML/BoxInterface/DeliveryBoxHud.uxml";
        private const string CashRegisterOverlayUxmlPath = "Assets/UI/UXML/Stations/DeskStation/CashRegisterOverlay.uxml";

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

        private static UiItemIconCatalog LoadRealIconCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UiItemIconCatalog>(IconCatalogPath);
            Assert.IsNotNull(catalog, $"Expected UiItemIconCatalog at '{IconCatalogPath}'.");
            return catalog;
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

        private static int CountVisualElements(VisualElement root)
        {
            int count = 0;
            root.Query<VisualElement>().ForEach(_ => count++);
            return count;
        }

        [Test]
        public void Given_DeskRequestDisplayWithRealIconResolver_When_RenderingOpticalAndRepairItems_Then_BindsSpritesClearsOnResetAndPreservesIgnorePicking()
        {
            var iconCatalog = LoadRealIconCatalog();
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);

            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(DeskRequestDisplayUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at '{DeskRequestDisplayUxmlPath}'.");

            VisualElement root = visualTree.Instantiate();
            int initialCount = CountVisualElements(root);

            var go = new GameObject("Ui007DeskRequestDisplayTest");
            _createdObjects.Add(go);
            var view = go.AddComponent<DeskRequestDisplayView>();
            view.SetIconResolver(resolver);
            view.BindVisualTree(root);

            var img0 = root.Q<Image>("desk_item_icon_img_0");
            var img1 = root.Q<Image>("desk_item_icon_img_1");
            var img2 = root.Q<Image>("desk_item_icon_img_2");
            Assert.IsNotNull(img0);
            Assert.IsNotNull(img1);
            Assert.IsNotNull(img2);
            Assert.IsNull(img0.sprite);
            Assert.IsNull(img1.sprite);
            Assert.IsNull(img2.sprite);

            // Optical order: Frame + Lens + Optical Rx service
            view.AddItemToView("frame_plastic_square", isCollected: true, displayNameOverride: "Plastic Square Frame");
            view.AddItemToView("lens_clear", isCollected: true, displayNameOverride: "Clear Lens");
            view.AddItemToView(UiIconKeys.ServiceOpticalRx, isCollected: false, displayNameOverride: UiStringKeys.CustomerServiceOptical);

            Assert.AreSame(resolver.Resolve("frame_plastic_square"), img0.sprite);
            Assert.AreSame(resolver.Resolve("lens_clear"), img1.sprite);
            Assert.AreSame(resolver.Resolve(UiIconKeys.ServiceOpticalRx), img2.sprite);
            Assert.AreNotSame(iconCatalog.FallbackSprite, img0.sprite);
            Assert.AreNotSame(iconCatalog.FallbackSprite, img1.sprite);
            Assert.AreNotSame(iconCatalog.FallbackSprite, img2.sprite);

            // Reset clears sprites on all recycled slots
            view.ClearItemList();
            Assert.IsNull(img0.sprite);
            Assert.IsNull(img1.sprite);
            Assert.IsNull(img2.sprite);

            // Repair service keys
            view.AddItemToView(UiIconKeys.ServiceRepairScrew, isCollected: false, displayNameOverride: UiStringKeys.StationRepairTaskLooseScrew);
            view.AddItemToView(UiIconKeys.ServiceRepairBent, isCollected: false, displayNameOverride: UiStringKeys.StationRepairTaskBentFrame);
            view.AddItemToView(UiIconKeys.ServiceRepairArm, isCollected: true, displayNameOverride: UiStringKeys.StationRepairTaskBrokenArm);

            Assert.AreSame(resolver.Resolve(UiIconKeys.ServiceRepairScrew), img0.sprite);
            Assert.AreSame(resolver.Resolve(UiIconKeys.ServiceRepairBent), img1.sprite);
            Assert.AreSame(resolver.Resolve(UiIconKeys.ServiceRepairArm), img2.sprite);

            Assert.AreEqual(initialCount, CountVisualElements(root), "DeskRequestDisplayView must not create procedural VisualElements.");
            AssertAllDescendantsIgnorePicking(root);
        }

        [Test]
        public void Given_DeliveryBoxHudWithRealIconResolver_When_RenderedWithItemAndEmpty_Then_BindsSpriteHidesThumbOnEmptyAndPreservesIgnorePicking()
        {
            var iconCatalog = LoadRealIconCatalog();
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);

            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(DeliveryBoxHudUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at '{DeliveryBoxHudUxmlPath}'.");

            VisualElement root = visualTree.Instantiate();
            int initialCount = CountVisualElements(root);

            var go = new GameObject("Ui007DeliveryBoxHudTest");
            _createdObjects.Add(go);
            go.AddComponent<UIDocument>();
            var controller = go.AddComponent<BoxInterfaceController>();
            controller.SetIconResolver(resolver);
            controller.BindVisualTree(root);

            var thumbFrame = root.Q<VisualElement>("delivery-box-thumb-frame");
            var iconImg = root.Q<Image>("delivery-box-item-icon");
            var itemLabel = root.Q<Label>("delivery-box-item-label");

            Assert.IsNotNull(thumbFrame);
            Assert.IsNotNull(iconImg);
            Assert.IsNotNull(itemLabel);
            Assert.IsTrue(thumbFrame.ClassListContains(UIConstants.HiddenClass));

            controller.RenderBoxDisplay("frame_metal_aviator", "Metal Aviator Frame", 5);
            Assert.IsFalse(thumbFrame.ClassListContains(UIConstants.HiddenClass));
            Assert.AreSame(resolver.Resolve("frame_metal_aviator"), iconImg.sprite);
            Assert.AreNotSame(iconCatalog.FallbackSprite, iconImg.sprite);
            Assert.AreEqual(string.Format(UiStringKeys.DeliveryBoxItemFormat, "Metal Aviator Frame", 5), itemLabel.text);

            // Empty box hides thumbnail via .is-hidden and clears .sprite
            controller.RenderBoxDisplay(null, null, 0);
            Assert.IsTrue(thumbFrame.ClassListContains(UIConstants.HiddenClass));
            Assert.IsNull(iconImg.sprite);
            Assert.AreEqual(UiStringKeys.DeliveryBoxEmpty, itemLabel.text);

            Assert.AreEqual(initialCount, CountVisualElements(root), "BoxInterfaceController must not create procedural VisualElements.");
            AssertAllDescendantsIgnorePicking(root);
        }

        [Test]
        public void Given_CashRegisterOverlayWithRealIconResolver_When_RenderingSession_Then_BindsAllThreeImpulseRackSpritesDeclaratively()
        {
            var iconCatalog = LoadRealIconCatalog();
            var resolver = new UiItemIconResolver(iconCatalog, logMissingWarningsInEditor: false);

            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(CashRegisterOverlayUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at '{CashRegisterOverlayUxmlPath}'.");

            VisualElement root = visualTree.Instantiate();
            int initialCount = CountVisualElements(root);

            var go = new GameObject("Ui007CashRegisterViewTest");
            _createdObjects.Add(go);
            var view = go.AddComponent<CashRegisterView>();
            view.SetIconResolver(resolver);
            view.BindVisualTree(root);

            var session = new CashRegisterSession(
                totalSaleAmount: 75.00m,
                tipAmount: 0m,
                channel: PaymentChannel.Cash,
                cashTendered: 80.00m);

            view.RenderSession(session, inventoryService: null, catalogProvider: InMemoryCatalogProvider.CreateDefault());

            var distinctSprites = new HashSet<Sprite>();
            for (int i = 0; i < InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT; i++)
            {
                string expectedKey = InventoryPoolRules.GetImpulseItemIdForSlot(i);
                var frame = root.Q<VisualElement>($"impulseSlot{i}ThumbFrame");
                var img = root.Q<Image>($"impulseSlot{i}Icon");
                var lbl = root.Q<Label>($"impulseSlot{i}Label");

                Assert.IsNotNull(frame, $"Missing impulseSlot{i}ThumbFrame");
                Assert.IsNotNull(img, $"Missing impulseSlot{i}Icon");
                Assert.IsNotNull(lbl, $"Missing impulseSlot{i}Label");
                Assert.AreEqual(PickingMode.Ignore, frame.pickingMode);
                Assert.AreEqual(PickingMode.Ignore, img.pickingMode);
                Assert.AreSame(resolver.Resolve(expectedKey), img.sprite);
                Assert.AreNotSame(iconCatalog.FallbackSprite, img.sprite);
                Assert.IsTrue(distinctSprites.Add(img.sprite), $"Impulse slot {i} must bind a unique sprite.");
            }

            Assert.AreEqual(3, distinctSprites.Count);
            Assert.AreEqual(initialCount, CountVisualElements(root), "CashRegisterView must not create procedural VisualElements.");
        }
    }
}
