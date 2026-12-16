using System.Collections;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using UnityEngine;
using UnityEngine.TestTools;

namespace OpticalShop.PlayMode.Tests
{
    public class PlayModeAssemblySmokeTests
    {
        private GameObject _rootObject;
        private int _previousTargetFrameRate;

        [SetUp]
        public void SetUp()
        {
            _previousTargetFrameRate = UnityEngine.Application.targetFrameRate;
            UnityEngine.Application.targetFrameRate = -1;

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Application.targetFrameRate = _previousTargetFrameRate;

            if (_rootObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_rootObject);
                _rootObject = null;
            }

            if (GameCompositionRoot.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(GameCompositionRoot.Instance.gameObject);
            }

            Assert.IsNull(GameCompositionRoot.Instance, "GameCompositionRoot.Instance must be cleared on TearDown.");
        }

        [UnityTest]
        public IEnumerator Given_GameObjectWithCompositionRoot_When_AwakeCompletes_Then_InitializesWithoutTenFpsCap()
        {
            _rootObject = new GameObject("PlayModeSmoke_GameCompositionRoot");
            var compositionRoot = _rootObject.AddComponent<GameCompositionRoot>();

            yield return null;

            Assert.IsNotNull(compositionRoot);
            Assert.IsTrue(compositionRoot.IsInitialized);
            Assert.AreSame(compositionRoot, GameCompositionRoot.Instance);
            Assert.AreNotEqual(10, UnityEngine.Application.targetFrameRate);
            Assert.AreEqual(-1, UnityEngine.Application.targetFrameRate);

            Assert.IsNotNull(compositionRoot.EventBus);
            Assert.IsNotNull(compositionRoot.AudioPort);
            Assert.IsNotNull(compositionRoot.SaveStoragePort);
            Assert.IsNotNull(compositionRoot.JsonSerializerPort);
            Assert.IsNotNull(compositionRoot.Inventory);
            Assert.IsNotNull(compositionRoot.StationQuery);
            Assert.IsNotNull(compositionRoot.DayCycleRepository);
            Assert.IsNotNull(compositionRoot.WalletRepository);
            Assert.IsNotNull(compositionRoot.OpenShopUseCase);
        }
    }
}
