using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    public class GlobalHotkeyRouterTests
    {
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

        [Test]
        public void Given_GlobalHotkeyRouter_When_EscapeOrEarlyClosePressed_Then_RoutesWithCorrectPrecedenceAndGuards()
        {
            var go = new GameObject("GlobalHotkeyRouterTest");
            _createdObjects.Add(go);
            var router = go.AddComponent<GlobalHotkeyRouter>();

            bool isReady = false;
            bool isPaused = false;
            bool isEarlyCloseEligible = true;
            int escapeCount = 0;
            int earlyCloseCount = 0;

            router.BindHandlers(
                () => isReady,
                () => isPaused,
                () => isEarlyCloseEligible,
                () => escapeCount++,
                () => earlyCloseCount++);

            Assert.IsFalse(router.ProcessHotkeys(true, true));
            Assert.AreEqual(0, escapeCount);
            Assert.AreEqual(0, earlyCloseCount);

            isReady = true;

            // [Esc] takes precedence over [T] on the same frame
            Assert.IsTrue(router.ProcessHotkeys(true, true));
            Assert.AreEqual(1, escapeCount);
            Assert.AreEqual(0, earlyCloseCount);

            // [T] is blocked while paused, while [Esc] still works
            isPaused = true;
            Assert.IsFalse(router.ProcessHotkeys(false, true));
            Assert.AreEqual(0, earlyCloseCount);
            Assert.IsTrue(router.ProcessHotkeys(true, false));
            Assert.AreEqual(2, escapeCount);

            // [T] is blocked when not eligible
            isPaused = false;
            isEarlyCloseEligible = false;
            Assert.IsFalse(router.ProcessHotkeys(false, true));
            Assert.AreEqual(0, earlyCloseCount);

            // [T] fires when ready, unpaused, and eligible
            isEarlyCloseEligible = true;
            Assert.IsTrue(router.ProcessHotkeys(false, true));
            Assert.AreEqual(1, earlyCloseCount);
            Assert.AreEqual(2, escapeCount);
        }

        [Test]
        public void Given_GlobalHotkeyRouterBoundToUninitializedCompositionRoot_When_HotkeysProcessed_Then_IgnoresInputWithoutThrowing()
        {
            var go = new GameObject("GlobalHotkeyRouterUninitializedRootTest");
            _createdObjects.Add(go);
            var root = go.AddComponent<GameCompositionRoot>();
            var router = go.AddComponent<GlobalHotkeyRouter>();
            router.Bind(root);

            Assert.IsFalse(root.IsInitialized);
            Assert.IsFalse(router.ProcessHotkeys(true, true));
        }
    }
}
