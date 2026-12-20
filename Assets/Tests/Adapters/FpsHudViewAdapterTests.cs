using System.Collections.Generic;
using Blocks.Gameplay.Core;
using NUnit.Framework;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.Tests
{
    public class FpsHudViewAdapterTests
    {
        private const string GameHudUxmlPath = "Assets/UI/UXML/HUD/GameHUD.uxml";

        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;
        private float _previousTimeScale;
        private readonly List<Object> _createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _previousLockState = UnityEngine.Cursor.lockState;
            _previousCursorVisible = UnityEngine.Cursor.visible;
            _previousTimeScale = Time.timeScale;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            UnityEngine.Cursor.lockState = _previousLockState;
            UnityEngine.Cursor.visible = _previousCursorVisible;

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private FpsHudViewAdapter CreateAdapter(string name)
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go.AddComponent<FpsHudViewAdapter>();
        }

        [Test]
        public void Given_GameHudUxml_When_BoundToFpsHudViewAdapter_Then_QueriesAllPauseQuitAndEarlyCloseElementsWithUiStringKeys()
        {
            const string pauseMenuUxmlPath = "Assets/UI/UXML/Pause/PauseMenu.uxml";

            // 1. Verify GameHUD.uxml binds Early-Close banner and no longer embeds pause-menu-overlay
            var hudVisualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GameHudUxmlPath);
            Assert.IsNotNull(hudVisualTree, $"Expected UXML asset at {GameHudUxmlPath}");

            var hudRoot = hudVisualTree.Instantiate();
            var hudAdapter = CreateAdapter("HudAdapterUxmlTest");
            hudAdapter.BindVisualTree(hudRoot);

            var earlyCloseBanner = hudRoot.Q<VisualElement>("early-close-banner");
            var earlyCloseLabel = hudRoot.Q<Label>("lbl-early-close");

            Assert.IsNotNull(earlyCloseBanner);
            Assert.IsNotNull(earlyCloseLabel);
            Assert.IsNull(hudRoot.Q<VisualElement>("pause-menu-overlay"),
                "Pause overlay must live in PauseMenu.uxml after UI-002 Pause Split.");
            Assert.AreEqual(UiStringKeys.HudEarlyClosePrompt, earlyCloseLabel.text);
            Assert.IsTrue(earlyCloseBanner.ClassListContains(UIConstants.HiddenClass));

            // 2. Verify dedicated PauseMenu.uxml binds all Pause/Settings/Quit elements to PauseMenuViewAdapter
            var pauseVisualTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(pauseMenuUxmlPath);
            Assert.IsNotNull(pauseVisualTree, $"Expected UXML asset at {pauseMenuUxmlPath}");

            var pauseGo = new GameObject("PauseMenuAdapterUxmlTest");
            try
            {
                pauseGo.AddComponent<UIDocument>();
                var pauseAdapter = pauseGo.AddComponent<PauseMenuViewAdapter>();
                var pauseRoot = pauseVisualTree.Instantiate();
                pauseAdapter.BindVisualTree(pauseRoot);
                pauseAdapter.EnsureInitialized();

                var pauseOverlay = pauseRoot.Q<VisualElement>("pause-menu-overlay");
                var pausePanel = pauseRoot.Q<VisualElement>("pause-panel");
                var quitConfirmPanel = pauseRoot.Q<VisualElement>("pause-quit-confirm-panel");
                var pauseTitle = pauseRoot.Q<Label>("lbl-pause-title");
                var resumeBtn = pauseRoot.Q<Button>("btn-pause-resume");
                var settingsBtn = pauseRoot.Q<Button>("btn-pause-settings");
                var skipToggle = pauseRoot.Q<Toggle>("toggle-pause-skip-guided-prompts");
                var quitBtn = pauseRoot.Q<Button>("btn-pause-quit");
                var quitConfirmTitle = pauseRoot.Q<Label>("lbl-pause-quit-title");
                var quitConfirmMessage = pauseRoot.Q<Label>("lbl-pause-quit-message");
                var quitConfirmAccept = pauseRoot.Q<Button>("btn-pause-quit-confirm");
                var quitConfirmCancel = pauseRoot.Q<Button>("btn-pause-quit-cancel");

                Assert.IsNotNull(pauseOverlay);
                Assert.IsNotNull(pausePanel);
                Assert.IsNotNull(quitConfirmPanel);
                Assert.IsNotNull(pauseTitle);
                Assert.IsNotNull(resumeBtn);
                Assert.IsNotNull(settingsBtn);
                Assert.IsNotNull(skipToggle);
                Assert.IsNotNull(quitBtn);
                Assert.IsNotNull(quitConfirmTitle);
                Assert.IsNotNull(quitConfirmMessage);
                Assert.IsNotNull(quitConfirmAccept);
                Assert.IsNotNull(quitConfirmCancel);

                Assert.AreEqual(UiStringKeys.PauseTitle, pauseTitle.text);
                Assert.AreEqual(UiStringKeys.PauseResume, resumeBtn.text);
                Assert.AreEqual(UiStringKeys.PauseSettings, settingsBtn.text);
                Assert.AreEqual(UiStringKeys.PauseSkipGuidedPrompts, skipToggle.label);
                Assert.AreEqual(UiStringKeys.PauseQuitToMenu, quitBtn.text);
                Assert.AreEqual(UiStringKeys.PauseQuitConfirmTitle, quitConfirmTitle.text);
                Assert.AreEqual(UiStringKeys.PauseQuitConfirmMessage, quitConfirmMessage.text);
                Assert.AreEqual(UiStringKeys.PauseQuitConfirmAccept, quitConfirmAccept.text);
                Assert.AreEqual(UiStringKeys.PauseQuitConfirmCancel, quitConfirmCancel.text);

                Assert.IsTrue(pauseOverlay.ClassListContains(UIConstants.HiddenClass));
                Assert.IsTrue(pausePanel.ClassListContains(UIConstants.HiddenClass));
                Assert.IsTrue(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

                pauseAdapter.SetPauseMenuVisible(true);
                Assert.IsTrue(pauseAdapter.IsPauseMenuVisible);
                Assert.IsFalse(pauseOverlay.ClassListContains(UIConstants.HiddenClass));
                Assert.IsFalse(pausePanel.ClassListContains(UIConstants.HiddenClass));
                Assert.IsTrue(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

                pauseAdapter.ShowQuitConfirmation();
                Assert.IsTrue(pauseAdapter.IsQuitConfirmationVisible);
                Assert.IsTrue(pausePanel.ClassListContains(UIConstants.HiddenClass));
                Assert.IsFalse(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

                pauseAdapter.CancelQuitConfirmation();
                Assert.IsFalse(pauseAdapter.IsQuitConfirmationVisible);
                Assert.IsFalse(pausePanel.ClassListContains(UIConstants.HiddenClass));
                Assert.IsTrue(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));

                pauseAdapter.SetPauseMenuVisible(false);
                Assert.IsFalse(pauseAdapter.IsPauseMenuVisible);
                Assert.IsTrue(pauseOverlay.ClassListContains(UIConstants.HiddenClass));
                Assert.IsTrue(pausePanel.ClassListContains(UIConstants.HiddenClass));
                Assert.IsTrue(quitConfirmPanel.ClassListContains(UIConstants.HiddenClass));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(pauseGo);
            }
        }

        [Test]
        public void Given_HeadlessFpsHudViewAdapterWithoutVisualTree_When_PauseQuitAndPromptCalled_Then_UpdatesStateWithoutThrowing()
        {
            var adapter = CreateAdapter("HudAdapterHeadlessTest");
            adapter.EnsureInitialized();

            adapter.SetInteractionPrompt(true, "Open Desk [E]");
            Assert.IsTrue(adapter.IsInteractionPromptVisible);
            Assert.AreEqual("Open Desk [E]", adapter.CurrentInteractionPromptText);

            adapter.SetInteractionPrompt(false, null);
            Assert.IsFalse(adapter.IsInteractionPromptVisible);
            Assert.AreEqual(string.Empty, adapter.CurrentInteractionPromptText);

            adapter.SetPauseMenuVisible(true);
            Assert.IsTrue(adapter.IsPauseMenuVisible);
            Assert.IsFalse(adapter.IsQuitConfirmationVisible);

            adapter.ShowQuitConfirmation();
            Assert.IsTrue(adapter.IsQuitConfirmationVisible);

            adapter.CancelQuitConfirmation();
            Assert.IsFalse(adapter.IsQuitConfirmationVisible);
            Assert.IsTrue(adapter.IsPauseMenuVisible);

            bool quitCalled = false;
            adapter.QuitActionOverride = () => quitCalled = true;
            adapter.ShowQuitConfirmation();
            adapter.ConfirmQuitWithoutSaving();

            Assert.IsTrue(quitCalled);
            Assert.AreEqual(1, adapter.QuitConfirmedCount);
            Assert.IsFalse(adapter.IsPauseMenuVisible);
            Assert.IsFalse(adapter.IsQuitConfirmationVisible);
        }

        [Test]
        public void Given_CursorPromptEvents_When_RaisedOnBoundAdapter_Then_UpdatesOnlyBoundInstanceAndUnbindsCleanly()
        {
            var enterEvent = ScriptableObject.CreateInstance<StringEvent>();
            var exitEvent = ScriptableObject.CreateInstance<GameEvent>();
            _createdObjects.Add(enterEvent);
            _createdObjects.Add(exitEvent);

            var boundAdapter = CreateAdapter("HudAdapterBound");
            var otherAdapter = CreateAdapter("HudAdapterOther");

            boundAdapter.BindCursorPromptEvents(enterEvent, exitEvent);

            enterEvent.Raise("Interact [E]");
            Assert.IsTrue(boundAdapter.IsInteractionPromptVisible);
            Assert.AreEqual("Interact [E]", boundAdapter.CurrentInteractionPromptText);
            Assert.IsFalse(otherAdapter.IsInteractionPromptVisible);

            exitEvent.Raise();
            Assert.IsFalse(boundAdapter.IsInteractionPromptVisible);
            Assert.AreEqual(string.Empty, boundAdapter.CurrentInteractionPromptText);

            boundAdapter.BindCursorPromptEvents(null, null);
            enterEvent.Raise("Ignored After Unbind");
            Assert.IsFalse(boundAdapter.IsInteractionPromptVisible);
            Assert.AreEqual(string.Empty, boundAdapter.CurrentInteractionPromptText);
        }
    }
}
