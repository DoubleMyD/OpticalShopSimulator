using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Adapters.UI;
using UnityEngine;

namespace OpticalShop.Adapters.Tests
{
    public class UiFocusServiceTests
    {
        private static (UiFocusService service, List<CInputHandler.InputState> stateLog, List<bool> lockLog) CreateSpyService()
        {
            var stateLog = new List<CInputHandler.InputState>();
            var lockLog = new List<bool>();
            var service = new UiFocusService(
                state => stateLog.Add(state),
                locked => lockLog.Add(locked));
            return (service, stateLog, lockLog);
        }

        [Test]
        public void Given_EmptyFocusService_When_SingleModalPushedAndPopped_Then_TogglesInputStateAndCursorCleanly()
        {
            var (service, stateLog, lockLog) = CreateSpyService();
            var owner = new object();

            Assert.IsFalse(service.HasActiveFocus);
            Assert.IsNull(service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);
            Assert.IsTrue(service.IsCursorLocked);
            Assert.IsFalse(service.IsCursorVisible);

            service.PushFocus(owner, CInputHandler.InputState.UI);

            Assert.IsTrue(service.HasActiveFocus);
            Assert.AreEqual(1, service.FocusDepth);
            Assert.AreSame(owner, service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.UI, service.CurrentInputState);
            Assert.IsFalse(service.IsCursorLocked);
            Assert.IsTrue(service.IsCursorVisible);
            CollectionAssert.AreEqual(new[] { CInputHandler.InputState.UI }, stateLog);
            CollectionAssert.AreEqual(new[] { false }, lockLog);

            service.PopFocus(owner);

            Assert.IsFalse(service.HasActiveFocus);
            Assert.AreEqual(0, service.FocusDepth);
            Assert.IsNull(service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);
            Assert.IsTrue(service.IsCursorLocked);
            Assert.IsFalse(service.IsCursorVisible);
            CollectionAssert.AreEqual(new[] { CInputHandler.InputState.UI, CInputHandler.InputState.Player }, stateLog);
            CollectionAssert.AreEqual(new[] { false, true }, lockLog);
        }

        [Test]
        public void Given_NestedModals_When_TopModalPopped_Then_KeepsUiFocusAndUnlockedCursorUntilAllPopped()
        {
            var (service, stateLog, lockLog) = CreateSpyService();
            var laptopOwner = new object();
            var pauseOwner = new object();

            service.PushFocus(laptopOwner, CInputHandler.InputState.UI);
            service.PushFocus(pauseOwner, CInputHandler.InputState.UI);

            Assert.AreEqual(2, service.FocusDepth);
            Assert.AreSame(pauseOwner, service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.UI, service.CurrentInputState);
            Assert.IsFalse(service.IsCursorLocked);
            Assert.IsTrue(service.IsCursorVisible);

            // Closing Pause while Laptop remains open must NOT lock cursor or restore Player input
            service.PopFocus(pauseOwner);

            Assert.IsTrue(service.HasActiveFocus);
            Assert.AreEqual(1, service.FocusDepth);
            Assert.AreSame(laptopOwner, service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.UI, service.CurrentInputState);
            Assert.IsFalse(service.IsCursorLocked);
            Assert.IsTrue(service.IsCursorVisible);
            CollectionAssert.AreEqual(new[] { false, false, false }, lockLog);

            service.PopFocus(laptopOwner);

            Assert.IsFalse(service.HasActiveFocus);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);
            Assert.IsTrue(service.IsCursorLocked);
            Assert.IsFalse(service.IsCursorVisible);
            CollectionAssert.AreEqual(
                new[]
                {
                    CInputHandler.InputState.UI,
                    CInputHandler.InputState.UI,
                    CInputHandler.InputState.UI,
                    CInputHandler.InputState.Player
                },
                stateLog);
            CollectionAssert.AreEqual(new[] { false, false, false, true }, lockLog);
        }

        [Test]
        public void Given_NestedModals_When_TryHandleEscapeCalled_Then_InvokesTopMostCallbackInLifoOrderAndReturnsFalseWhenEmpty()
        {
            var (service, _, _) = CreateSpyService();
            var laptopOwner = new object();
            var pauseOwner = new object();
            var events = new List<string>();

            Assert.IsFalse(service.TryHandleEscape());

            service.PushFocus(laptopOwner, CInputHandler.InputState.UI, () =>
            {
                events.Add("laptop_close");
                service.PopFocus(laptopOwner);
            });

            service.PushFocus(pauseOwner, CInputHandler.InputState.UI, () =>
            {
                events.Add("pause_close");
                service.PopFocus(pauseOwner);
            });

            Assert.IsTrue(service.TryHandleEscape());
            CollectionAssert.AreEqual(new[] { "pause_close" }, events);
            Assert.AreSame(laptopOwner, service.ActiveOwner);

            Assert.IsTrue(service.TryHandleEscape());
            CollectionAssert.AreEqual(new[] { "pause_close", "laptop_close" }, events);
            Assert.IsFalse(service.HasActiveFocus);

            Assert.IsFalse(service.TryHandleEscape());
        }

        [Test]
        public void Given_TopModalWithoutEscapeCallbackOverLowerModal_When_TryHandleEscapeCalled_Then_ReturnsFalseWithoutInvokingLowerModal()
        {
            var (service, _, _) = CreateSpyService();
            var laptopOwner = new object();
            var registerOwner = new object();
            bool laptopEscaped = false;

            service.PushFocus(laptopOwner, CInputHandler.InputState.UI, () => laptopEscaped = true);
            service.PushFocus(registerOwner, CInputHandler.InputState.UI, onEscape: null);

            Assert.IsFalse(service.TryHandleEscape());
            Assert.IsFalse(laptopEscaped);
            Assert.AreSame(registerOwner, service.ActiveOwner);
        }

        [Test]
        public void Given_SameOwnerPushedTwice_When_UpdatedInPlace_Then_DoesNotDuplicateStackAndSinglePopEmpties()
        {
            var (service, _, _) = CreateSpyService();
            var owner = new object();
            int firstCount = 0;
            int secondCount = 0;

            service.PushFocus(owner, CInputHandler.InputState.UI, () => firstCount++);
            service.PushFocus(owner, CInputHandler.InputState.Minigame, () => secondCount++);

            Assert.AreEqual(1, service.FocusDepth);
            Assert.AreEqual(CInputHandler.InputState.Minigame, service.CurrentInputState);

            Assert.IsTrue(service.TryHandleEscape());
            Assert.AreEqual(0, firstCount);
            Assert.AreEqual(1, secondCount);

            service.PopFocus(owner);
            Assert.IsFalse(service.HasActiveFocus);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);

            // Repeated and unknown pops are safe no-ops
            service.PopFocus(owner);
            service.PopFocus(new object());
            service.PopFocus(null);
            Assert.IsFalse(service.HasActiveFocus);
        }

        [Test]
        public void Given_StackedOwners_When_LowerOwnerPoppedOutOfOrder_Then_PreservesTopMostFocusState()
        {
            var (service, _, _) = CreateSpyService();
            var lower = new object();
            var upper = new object();

            service.PushFocus(lower, CInputHandler.InputState.UI);
            service.PushFocus(upper, CInputHandler.InputState.Minigame);

            service.PopFocus(lower);

            Assert.IsTrue(service.HasActiveFocus);
            Assert.AreEqual(1, service.FocusDepth);
            Assert.AreSame(upper, service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.Minigame, service.CurrentInputState);
            Assert.IsFalse(service.IsCursorLocked);

            service.PopFocus(upper);

            Assert.IsFalse(service.HasActiveFocus);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);
            Assert.IsTrue(service.IsCursorLocked);
        }

        [Test]
        public void Given_PlayerOverlayOverUiModal_When_Evaluated_Then_KeepsUiInputStateAndUnlockedCursorUntilUiModalPops()
        {
            var (service, _, _) = CreateSpyService();
            var laptopOwner = new object();
            var dialogueOwner = new object();

            service.PushFocus(laptopOwner, CInputHandler.InputState.UI);
            service.PushFocus(dialogueOwner, CInputHandler.InputState.Player);

            Assert.AreEqual(2, service.FocusDepth);
            Assert.AreEqual(CInputHandler.InputState.UI, service.CurrentInputState);
            Assert.IsFalse(service.IsCursorLocked);
            Assert.IsTrue(service.IsCursorVisible);

            service.PopFocus(laptopOwner);

            Assert.AreEqual(1, service.FocusDepth);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);
            Assert.IsTrue(service.IsCursorLocked);
            Assert.IsFalse(service.IsCursorVisible);
        }

        [Test]
        public void Given_ActiveModals_When_ClearCalled_Then_EmptiesStackAndRestoresPlayerFocus()
        {
            var (service, stateLog, lockLog) = CreateSpyService();
            service.PushFocus(new object(), CInputHandler.InputState.UI);
            service.PushFocus(new object(), CInputHandler.InputState.UI);

            service.Clear();

            Assert.IsFalse(service.HasActiveFocus);
            Assert.AreEqual(0, service.FocusDepth);
            Assert.IsNull(service.ActiveOwner);
            Assert.AreEqual(CInputHandler.InputState.Player, service.CurrentInputState);
            Assert.IsTrue(service.IsCursorLocked);
            Assert.IsFalse(service.IsCursorVisible);
            Assert.AreEqual(CInputHandler.InputState.Player, stateLog[stateLog.Count - 1]);
            Assert.IsTrue(lockLog[lockLog.Count - 1]);

            // Calling Clear when already empty is a no-op
            int logCountBefore = stateLog.Count;
            service.Clear();
            Assert.AreEqual(logCountBefore, stateLog.Count);
        }

        [Test]
        public void Given_CInputHandlerComponent_When_FocusPushedAndPopped_Then_SynchronizesInputStateAndCursorLocked()
        {
            var previousLockState = Cursor.lockState;
            bool previousVisible = Cursor.visible;
            var go = new GameObject("UiFocusServiceTestInputHandler");

            try
            {
                var inputHandler = go.AddComponent<CInputHandler>();
                var service = new UiFocusService(inputHandler);
                var modal = new object();

                service.PushFocus(modal, CInputHandler.InputState.UI);
                Assert.AreEqual(CInputHandler.InputState.UI, inputHandler.CurrentState);
                Assert.IsFalse(inputHandler.cursorLocked);
                Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
                Assert.IsTrue(Cursor.visible);

                service.PopFocus(modal);
                Assert.AreEqual(CInputHandler.InputState.Player, inputHandler.CurrentState);
                Assert.IsTrue(inputHandler.cursorLocked);
                Assert.IsFalse(Cursor.visible);
            }
            finally
            {
                Cursor.lockState = previousLockState;
                Cursor.visible = previousVisible;
                Object.DestroyImmediate(go);
            }
        }
    }
}
