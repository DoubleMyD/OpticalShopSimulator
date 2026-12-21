using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.DayCycle;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class Day1ChecklistViewAdapterTests
    {
        private const string ChecklistUxmlPath = "Assets/UI/UXML/HUD/Day1Checklist.uxml";

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        [Test]
        public void Given_Day1ChecklistUxml_When_BoundToAdapter_Then_RendersDeclarativeRowsNonModallyAcrossPhases()
        {
            var visualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(ChecklistUxmlPath);
            Assert.IsNotNull(visualTree, $"Expected UXML asset at {ChecklistUxmlPath}");

            var root = visualTree.CloneTree();
            var go = new GameObject("TestDay1ChecklistAdapter");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<Day1ChecklistViewAdapter>();
            adapter.BindVisualTree(root);

            var checklistRoot = root.Q<VisualElement>("day1-checklist-root");
            var card = root.Q<VisualElement>("day1-checklist-card");
            var lblTitle = root.Q<Label>("lbl-checklist-title");
            var lblPhase = root.Q<Label>("lbl-checklist-phase");
            var lblProgress = root.Q<Label>("lbl-checklist-progress");
            var lblFooter = root.Q<Label>("lbl-checklist-footer");
            var row0 = root.Q<VisualElement>("checklist-row-0");
            var row1 = root.Q<VisualElement>("checklist-row-1");
            var row2 = root.Q<VisualElement>("checklist-row-2");
            var row3 = root.Q<VisualElement>("checklist-row-3");
            var marker0 = root.Q<Label>("lbl-checklist-marker-0");
            var text0 = root.Q<Label>("lbl-checklist-text-0");

            Assert.IsNotNull(checklistRoot);
            Assert.IsNotNull(card);
            Assert.IsNotNull(row0);
            Assert.IsNotNull(row3);
            Assert.AreEqual(PickingMode.Ignore, checklistRoot.pickingMode);
            Assert.AreEqual(PickingMode.Ignore, card.pickingMode);
            Assert.AreEqual(UiStringKeys.Day1ChecklistTitle, lblTitle.text);
            Assert.AreEqual(UiStringKeys.Day1ChecklistFooterHint, lblFooter.text);
            Assert.IsTrue(card.ClassListContains(UIConstants.HiddenClass));

            var dcRepo = new InMemoryDayCycleRepository();
            var progRepo = new InMemoryShopProgressionRepository();
            var presenter = new Day1ChecklistPresenter(adapter, dcRepo, progRepo);
            adapter.InitializeStandalone(presenter);

            // Day 1 Morning: 4 visible rows, row 0 highlighted as current
            Assert.IsFalse(card.ClassListContains(UIConstants.HiddenClass));
            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseMorning, lblPhase.text);
            Assert.AreEqual("0/10", lblProgress.text);
            Assert.IsFalse(row0.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(row3.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(row0.ClassListContains("checklist-row--current"));
            Assert.AreEqual(UiStringKeys.Day1ChecklistMarkerCurrent, marker0.text);
            Assert.AreEqual(UiStringKeys.Day1StepStockShelves, text0.text);

            // Day 1 Night: only 2 rows visible, rows 2 & 3 hidden
            Assert.IsTrue(dcRepo.GetDayCycle().TransitionToOpen().IsSuccess);
            Assert.IsTrue(dcRepo.GetDayCycle().TransitionToNight().IsSuccess);
            presenter.NotifyPhaseChanged(DayPhase.Night, 1);

            Assert.AreEqual(UiStringKeys.Day1ChecklistPhaseNight, lblPhase.text);
            Assert.IsFalse(row0.ClassListContains(UIConstants.HiddenClass));
            Assert.IsFalse(row1.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(row2.ClassListContains(UIConstants.HiddenClass));
            Assert.IsTrue(row3.ClassListContains(UIConstants.HiddenClass));

            // Mark ReviewReport done -> row 0 gets done styling, row 1 becomes current
            presenter.NotifyLaptopTabSelected(LaptopTab.FinancialReports);
            Assert.IsTrue(row0.ClassListContains("checklist-row--done"));
            Assert.AreEqual(UiStringKeys.Day1ChecklistMarkerDone, marker0.text);
            Assert.IsTrue(row1.ClassListContains("checklist-row--current"));

            // SkipGuidedPrompts hides the card declaratively
            progRepo.GetProgression().SetSkipGuidedPrompts(true);
            presenter.NotifySkipGuidedPromptsChanged();
            Assert.IsTrue(card.ClassListContains(UIConstants.HiddenClass));
        }

        [Test]
        public void Given_NullVisualTreeRoot_When_Rendered_Then_AdapterRemainsResilientWithoutThrowing()
        {
            var go = new GameObject("TestDay1ChecklistAdapterHeadless");
            _createdObjects.Add(go);
            var adapter = go.AddComponent<Day1ChecklistViewAdapter>();

            Assert.DoesNotThrow(() => adapter.BindVisualTree(null));
            Assert.DoesNotThrow(() => adapter.Render(new Day1ChecklistViewModel
            {
                IsVisible = true,
                HeaderTitle = UiStringKeys.Day1ChecklistTitle,
                PhaseBadgeText = UiStringKeys.Day1ChecklistPhaseMorning,
                ProgressText = "0/10"
            }));
        }
    }
}