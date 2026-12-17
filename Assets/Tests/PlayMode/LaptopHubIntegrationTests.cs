using System.Collections;
using System.IO;
using Blocks.Gameplay.Stations.ShopApp;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Domain.DayCycle;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace OpticalShop.PlayMode.Tests
{
    public class LaptopHubIntegrationTests
    {
        private const string OpticalShopScenePath = "Assets/Scenes/OpticalShop.unity";
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;

        [SetUp]
        public void SetUp()
        {
            _previousLockState = UnityEngine.Cursor.lockState;
            _previousCursorVisible = UnityEngine.Cursor.visible;

            if (GameCompositionRoot.Instance != null)
            {
                Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }
        }

        [TearDown]
        public void TearDown()
        {
            var hub = Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            if (hub != null && hub.IsVisible)
            {
                hub.CloseHub();
            }

            UnityEngine.Cursor.lockState = _previousLockState;
            UnityEngine.Cursor.visible = _previousCursorVisible;

            if (GameCompositionRoot.Instance != null)
            {
                Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }
        }

        private static IEnumerator LoadOpticalShopSceneAsync()
        {
#if UNITY_EDITOR
            var parameters = new LoadSceneParameters(LoadSceneMode.Single);
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(OpticalShopScenePath, parameters);
            Assert.IsNotNull(op, "EditorSceneManager.LoadSceneAsyncInPlayMode returned null.");
            while (!op.isDone)
            {
                yield return null;
            }
            yield return null;
#else
            yield return SceneManager.LoadSceneAsync(Path.GetFileNameWithoutExtension(OpticalShopScenePath), LoadSceneMode.Single);
            yield return null;
#endif
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopScene_When_TabPressedOrShopPCInteracted_Then_LaptopHubOpensAndClosesCleanly()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must initialize in OpticalShop.unity.");
            Assert.IsTrue(gcr.IsInitialized);

            var shopPc = Object.FindAnyObjectByType<ShopPCStation>(FindObjectsInactive.Include);
            var laptopHub = Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(shopPc, "ShopPCStation must exist in OpticalShop.unity.");
            Assert.IsNotNull(laptopHub, "LaptopHubViewAdapter must be attached in OpticalShop.unity.");

            var uiDoc = laptopHub.GetComponent<UIDocument>();
            Assert.IsNotNull(uiDoc, "LaptopHubViewAdapter requires a UIDocument component.");
            Assert.IsNotNull(uiDoc.visualTreeAsset, "LaptopShopUIDocument must use LaptopHub.uxml.");
            Assert.IsTrue(uiDoc.visualTreeAsset.name.Contains("LaptopHub"), $"Expected LaptopHub.uxml but got '{uiDoc.visualTreeAsset.name}'.");
            Assert.AreEqual(UiStringKeys.PromptOpenLaptopHub, shopPc.InteractionPromptText);
            Assert.IsFalse(laptopHub.IsVisible, "Laptop Hub should start hidden.");

            var player = GameObject.Find("CPlayerCapsule");
            Assert.IsTrue(shopPc.CanInteract(player), "ShopPCStation must be interactable.");

            // Open via ShopPCStation interaction
            shopPc.Interact(player);
            yield return null;

            Assert.IsTrue(laptopHub.IsVisible, "Interacting with ShopPCStation must open LaptopHubViewAdapter.");
            Assert.IsTrue(laptopHub.IsInitialized);
            Assert.AreEqual(CursorLockMode.None, UnityEngine.Cursor.lockState);
            Assert.IsTrue(UnityEngine.Cursor.visible);

            // Toggle closed via [Tab] action (ToggleHub)
            laptopHub.ToggleHub();
            yield return null;

            Assert.IsFalse(laptopHub.IsVisible, "ToggleHub must close LaptopHubViewAdapter.");
            Assert.AreEqual(CursorLockMode.Locked, UnityEngine.Cursor.lockState);
            Assert.IsFalse(UnityEngine.Cursor.visible);

            // Toggle open again cleanly
            laptopHub.ToggleHub();
            yield return null;

            Assert.IsTrue(laptopHub.IsVisible, "ToggleHub must re-open LaptopHubViewAdapter.");
        }

        [UnityTest]
        public IEnumerator Given_OpticalShopSceneInOpenPhase_When_LaptopHubOpened_Then_EnablesLimitedModeWithoutPausingOperationalClock()
        {
            yield return LoadOpticalShopSceneAsync();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr);

            var openResult = gcr.OpenShopUseCase.Execute();
            Assert.IsTrue(openResult.IsSuccess, "OpenShopUseCase must transition Morning -> Open.");

            var shopPc = Object.FindAnyObjectByType<ShopPCStation>(FindObjectsInactive.Include);
            var laptopHub = Object.FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            Assert.IsNotNull(shopPc);
            Assert.IsNotNull(laptopHub);

            var player = GameObject.Find("CPlayerCapsule");
            shopPc.Interact(player);
            yield return null;

            var dayCycle = gcr.DayCycleRepository.GetDayCycle();
            Assert.AreEqual(DayPhase.Open, dayCycle.CurrentPhase);
            Assert.IsTrue(laptopHub.IsVisible);
            Assert.IsTrue(laptopHub.Presenter.IsLimitedMode, "Laptop Hub must enforce Limited Mode during DayPhase.Open.");
            Assert.Greater(Time.timeScale, 0f, "Opening Laptop Hub must not freeze Time.timeScale.");

            float timerBefore = dayCycle.OperationalTimerRemaining;
            float deadline = Time.realtimeSinceStartup + 0.25f;
            while (Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            float timerAfter = dayCycle.OperationalTimerRemaining;
            Assert.Less(timerAfter, timerBefore, "Operational clock must keep running while Laptop Hub is open in DayPhase.Open.");
        }
    }
}
