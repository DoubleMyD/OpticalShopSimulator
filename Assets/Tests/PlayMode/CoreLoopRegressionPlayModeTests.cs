using System.Collections;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.Placement;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.SnellenTest.UI;
using Blocks.Gameplay.UI.BoxInterface;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Placement;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace OpticalShop.PlayMode.Tests
{
    public class CoreLoopRegressionPlayModeTests
    {
        private IEnumerator LoadOpticalShopScene()
        {
            Time.timeScale = 1f;
            var loadOp = SceneManager.LoadSceneAsync("OpticalShop", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "OpticalShop scene must be enabled in Build Settings.");
            while (!loadOp.isDone)
                yield return null;

            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Given_Day1StarterBoxes_When_UnboxedViaBoxInterface_Then_StocksOnlyHeldBoxSkuAndRoutesImpulseRack()
        {
            yield return LoadOpticalShopScene();

            var gcr = GameCompositionRoot.Instance;
            Assert.IsNotNull(gcr, "GameCompositionRoot must be initialized in OpticalShop.unity.");

            var boxUi = UnityEngine.Object.FindAnyObjectByType<BoxInterfaceController>();
            Assert.IsNotNull(boxUi, "BoxInterfaceController must exist in OpticalShop.unity.");

            // Trigger Day 1 starter box delivery and allow DeliverySpawner to instantiate physical boxes
            gcr.InitializeDay1StarterBoxes();
            yield return null;

            var boxes = UnityEngine.Object.FindObjectsByType<DeliveryBox>();
            var frameBox = boxes.FirstOrDefault(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_FRAME_ID);
            var accBox = boxes.FirstOrDefault(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID);

            Assert.IsNotNull(frameBox, "BUG-001: DeliverySpawner must spawn the Day 1 Plastic Frame starter box.");
            Assert.IsNotNull(accBox, "BUG-001: DeliverySpawner must spawn the Day 1 Microfiber Cloth starter box.");
            StringAssert.Contains("x5", frameBox.InteractionPromptText, "BUG-001: Box prompt must show remaining quantity.");

            // Pick up frame box: must select ONLY frame_plastic_square, never alphabetically first acc_microfiber
            boxUi.OpenBoxInterface(frameBox);
            Assert.AreEqual(InventoryPoolRules.DAY1_STARTER_FRAME_ID, boxUi.SelectedItemId,
                "BUG-001: BoxInterfaceController must bind to the held box's SKU.");

            boxUi.ConsumeSelectedItem(toImpulseRack: false);

            Assert.AreEqual(4, frameBox.ContainedQuantity, "Held frame box quantity should decrement by 1.");
            Assert.AreEqual(4, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_FRAME_ID));
            Assert.AreEqual(1, gcr.Inventory.GetShelfQuantity(InventoryPoolRules.DAY1_STARTER_FRAME_ID));
            Assert.AreEqual(1, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID),
                "Stocking frames must not consume accessory boxed stock.");

            // Switch to accessory box and stock directly onto the Impulse Rack pool
            boxUi.CloseBoxInterface();
            boxUi.OpenBoxInterface(accBox);
            Assert.AreEqual(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID, boxUi.SelectedItemId);

            boxUi.ConsumeSelectedItem(toImpulseRack: true);

            Assert.AreEqual(1, gcr.Inventory.GetImpulseRackQuantity(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID),
                "BUG-001: Unboxing onto an impulse rack must increment the ImpulseRack pool.");
            Assert.AreEqual(0, gcr.Inventory.GetBoxedQuantity(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID));
            Assert.IsNull(boxUi.SelectedItemId, "Depleting the active box must close the box interface.");
        }

        [UnityTest]
        public IEnumerator Given_RepairFinishedWhileOpticalAtSnellen_When_RoutedToCheckoutAndPaid_Then_NavMeshResumesDeskClaimedAndExitsSatisfied()
        {
            yield return LoadOpticalShopScene();

            var gcr = GameCompositionRoot.Instance;
            var customerManager = UnityEngine.Object.FindAnyObjectByType<CustomerManager>();
            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>();
            var repairBench = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>();

            Assert.IsNotNull(gcr);
            Assert.IsNotNull(customerManager);
            Assert.IsNotNull(desk);
            Assert.IsNotNull(repairBench);

            customerManager.AutoTickInUpdate = false;

            // Stock shelf so Day 1 C2 (Optical) generates an order instead of ExitNeutralState
            gcr.Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_FRAME_ID, InventoryPoolRules.DAY1_STARTER_FRAME_QTY);
            gcr.Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_LENS_ID, InventoryPoolRules.DAY1_STARTER_LENS_QTY);

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess, "Shop must open cleanly.");
            customerManager.BeginOpenShopRoster();

            // 1. Spawn Day 1 C1 (Repair) and move into RepairWorkbenchMinigameState (disables NavMeshAgent via SmoothMoveToTarget)
            customerManager.Tick(11f);
            yield return null;

            var c1 = customerManager.ActiveCustomers.FirstOrDefault();
            Assert.IsNotNull(c1, "Day 1 C1 (Repair) should spawn at t=10s.");

            c1.Workflow.DispatchToRepairBench(repairBench);
            repairBench.NotifyCustomerArrived(c1.gameObject);
            c1.TransitionTo<RepairWorkbenchMinigameState>();

            var c1Agent = c1.GetComponent<NavMeshAgent>();
            Assert.IsNotNull(c1Agent);
            Assert.IsFalse(c1Agent.enabled, "Precondition: SmoothMoveToTarget disables NavMeshAgent during minigame.");

            // 2. Spawn Day 1 C2 (Optical), arrive at Desk, confirm order -> dispatches to Snellen Exam Chair
            customerManager.Tick(1f);
            yield return null;

            var c2 = customerManager.ActiveCustomers.FirstOrDefault(c => c != c1);
            Assert.IsNotNull(c2, "Day 1 C2 (Optical) should spawn once C1 enters WaitingForRepair.");

            desk.NotifyCustomerArrived(c2.gameObject);
            var evalResult = desk.ConfirmFrontDeskOrder();
            Assert.IsTrue(evalResult.IsSuccess, "Day 1 C2 Fair Price order confirmation must succeed.");

            Assert.AreSame(desk, c2.ReservedDesk, "Optical customer must retain Desk reference for post-Snellen return.");
            Assert.IsFalse(desk.IsDeskBusy,
                "BUG-002: DeskStation must be released when Optical customer leaves for Snellen Exam Chair.");

            // 3. Complete C1 repair while SmoothMoveToTarget is still active and route to Checkout
            var req = c1.Request;
            req.RepairCompleted = true;
            c1.SetRequest(req);
            c1.Workflow.RouteRepairCustomerToCheckout();
            yield return null;

            Assert.IsInstanceOf<CheckoutCashRegisterState>(c1.CurrentState);
            Assert.IsTrue(c1Agent.enabled && c1Agent.isOnNavMesh,
                "BUG-002: CheckoutCashRegisterState must re-enable NavMeshAgent and cancel SmoothMoveToTarget.");
            Assert.IsTrue(desk.IsOccupiedBy(c1.gameObject),
                "BUG-002: Repair customer must claim the freed DeskStation for checkout.");

            // 4. Warp C1 to Desk approach point so CheckoutCashRegisterState.Update notifies arrival
            var approach = desk.GetApproachPoint();
            c1.GetComponent<CustomerNavigator>().WarpTo(approach.position, approach.rotation);
            yield return null;

            Assert.AreEqual(DeskInteractionMode.CheckoutRegister, desk.CurrentMode,
                "DeskStation must enter CheckoutRegister mode once Repair customer arrives.");

            // 5. Complete checkout via Contactless POS (triggers HandleCheckoutCompleted -> CompleteInteraction(true))
            var openRes = desk.OpenCheckoutRegister(forcedPayment: ForcedPaymentMethod.CardPos);
            Assert.IsTrue(openRes.IsSuccess, "Opening Cash Register for Repair customer must succeed.");
            Assert.IsTrue(openRes.Value.StartPosApproval().IsSuccess);

            desk.TransactionManager.Tick(CashRegisterSession.POS_APPROVAL_DURATION_SECONDS + 0.1f);
            yield return null;

            Assert.IsInstanceOf<ExitSatisfiedState>(c1.CurrentState,
                "BUG-002: Completing checkout / printing receipt must transition Repair customer to ExitSatisfiedState.");
        }

        [UnityTest]
        public IEnumerator Given_SnellenExamStartedInOpticalShop_When_InteractiveConfirmTestedCancelledAndCompleted_Then_EnforcesFocusGuardAndViewLifecycle()
        {
            yield return LoadOpticalShopScene();

            var gcr = GameCompositionRoot.Instance;
            var station = UnityEngine.Object.FindAnyObjectByType<SnellenTestStation>();
            var view = UnityEngine.Object.FindAnyObjectByType<SnellenTestView>();
            var presenter = UnityEngine.Object.FindAnyObjectByType<SnellenTestPresenter>();
            var player = UnityEngine.Object.FindAnyObjectByType<CPlayerController>();
            var inputHandler = UnityEngine.Object.FindAnyObjectByType<CInputHandler>();

            Assert.IsNotNull(gcr, "GameCompositionRoot must exist in OpticalShop.unity.");
            Assert.IsNotNull(station, "SnellenTestStation must exist in OpticalShop.unity.");
            Assert.IsNotNull(view, "BUG-003: SnellenTestView must be active and wired on /SnellentestUIDocument.");
            Assert.IsNotNull(presenter, "BUG-003: SnellenTestPresenter must be active and wired on /SnellentestUIDocument.");
            Assert.IsNotNull(player, "CPlayerController must exist in OpticalShop.unity.");
            Assert.IsNotNull(inputHandler, "CInputHandler must exist in OpticalShop.unity.");
            Assert.IsTrue(FurniturePlacementPolicy.IsFixedAnchor("SnellenTestStation"),
                "BUG-003: Renamed /SnellenTestStation must remain protected as a fixed anchor.");
            Assert.IsFalse(view.IsVisible, "SnellenTestView must start hidden before an exam begins.");

            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess, "Shop must open cleanly.");
            station.SetCustomerSeated(true);

            // 1. Start exam -> pushes UiFocusService(Minigame), unlocks cursor, shows declarative Trial Frame view
            station.Interact(player.gameObject);
            yield return null;

            var session = station.ActiveSession;
            Assert.IsNotNull(session, "BUG-003: Interacting with seated SnellenTestStation must start a session.");
            Assert.IsTrue(session.IsActive);
            Assert.IsTrue(view.IsVisible, "BUG-003: SnellenTestPresenter must show SnellenTestView on exam start.");
            Assert.AreEqual(CInputHandler.InputState.Minigame, gcr.UiFocusService.CurrentInputState);
            Assert.AreEqual(CInputHandler.InputState.Minigame, inputHandler.CurrentState);
            Assert.IsFalse(gcr.UiFocusService.IsCursorLocked, "BUG-003: Cursor must be unlocked for Trial Frame buttons.");
            Assert.AreEqual(ExamPhase.OD_Sphere, session.CurrentStep.Phase);

            // 2. Interactive confirm at 0.00 D must be rejected with warning cue (prevents unintended Sloppy Fit)
            string lastCue = null;
            session.OnAudioCue += cue => lastCue = cue;

            Assert.IsFalse(session.TryConfirmInteractiveStep(),
                "BUG-003: Confirming OD Sphere at 0.00 D must be blocked.");
            Assert.AreEqual(ExamPhase.OD_Sphere, session.CurrentStep.Phase);
            Assert.AreEqual(UiStringKeys.StationSnellenSelectSphereFirst, lastCue);

            // 3. Cancel [RMB] -> pops UiFocusService back to Player, hides view, produces no ticket, keeps customer seated
            session.Cancel();
            yield return null;

            Assert.IsFalse(station.HasActiveSession);
            Assert.IsFalse(view.IsVisible, "BUG-003: Cancelling exam must hide SnellenTestView.");
            Assert.IsFalse(station.LastCompletedTicket.HasValue, "Cancelling exam must not generate a ticket.");
            Assert.IsTrue(station.IsCustomerSeated, "Customer must remain seated after manual exam cancel.");
            Assert.AreEqual(CInputHandler.InputState.Player, gcr.UiFocusService.CurrentInputState);
            Assert.IsTrue(gcr.UiFocusService.IsCursorLocked, "BUG-003: Cursor must re-lock on exam exit.");

            // 4. Re-enter exam and complete OD -> OS interactively with valid target lenses -> Perfect Fit ticket & focus restored
            station.Interact(player.gameObject);
            yield return null;

            session = station.ActiveSession;
            Assert.IsNotNull(session);
            Assert.IsTrue(view.IsVisible);

            session.UpdateCurrentValue(session.CurrentStep.TargetValue);
            Assert.IsTrue(session.TryConfirmInteractiveStep(), "Valid OD Sphere lens must confirm and advance to OS.");
            Assert.AreEqual(ExamPhase.OS_Sphere, session.CurrentStep.Phase);
            Assert.IsFalse(session.TryConfirmInteractiveStep(),
                "BUG-003: Confirming OS Sphere at 0.00 D must also be blocked.");

            session.UpdateCurrentValue(session.CurrentStep.TargetValue);
            Assert.IsTrue(session.TryConfirmInteractiveStep(), "Valid OS Sphere lens must finalize the exam.");
            yield return null;

            Assert.IsFalse(station.HasActiveSession);
            Assert.IsFalse(view.IsVisible, "Completing exam must hide SnellenTestView.");
            Assert.IsTrue(station.LastCompletedTicket.HasValue, "Completing exam must generate a PrescriptionTicket.");
            Assert.IsTrue(station.LastCompletedTicket.Value.PerfectFit, "Matching both target spheres must yield Perfect Fit.");
            Assert.AreEqual(CInputHandler.InputState.Player, gcr.UiFocusService.CurrentInputState);
            Assert.IsTrue(gcr.UiFocusService.IsCursorLocked, "Cursor must re-lock after exam completion.");
        }

        [UnityTest]
        public IEnumerator Given_GddInputBindings_When_PickingUpBoxWithFAndOpeningRepairBenchWithE_Then_EnforcesKeySplitAndSameFrameGuard()
        {
            yield return LoadOpticalShopScene();

            // 1. Verify GameplayInputSystem_Actions bindings match Master GDD §5 with no [RMB] cancel conflict
            using (var actions = new GameplayInputSystem_Actions())
            {
                Assert.IsTrue(actions.Player.PrimaryAction.bindings.Any(b => b.effectivePath == "<Keyboard>/e"),
                    "BUG-004: Player/PrimaryAction must be bound to [E].");
                Assert.IsFalse(actions.Player.PrimaryAction.bindings.Any(b => b.effectivePath == "<Mouse>/leftButton"),
                    "BUG-004: Player/PrimaryAction must not remain bound to [LMB].");
                Assert.IsTrue(actions.Player.Drop.bindings.Any(b => b.effectivePath == "<Keyboard>/f"),
                    "BUG-004: Player/Drop (pickup/drop) must be bound to [F].");
                Assert.IsTrue(actions.Minigame.Cancel.bindings.Any(b => b.effectivePath == "<Keyboard>/q"),
                    "BUG-004: Minigame/Cancel must be bound to [Q].");
                Assert.IsFalse(actions.Minigame.Cancel.bindings.Any(b => b.effectivePath == "<Mouse>/rightButton"),
                    "BUG-004: Minigame/Cancel must not conflict with Minigame/SecondaryAction on [RMB].");
                Assert.IsTrue(actions.Minigame.SecondaryAction.bindings.Any(b => b.effectivePath == "<Mouse>/rightButton"),
                    "BUG-004: Minigame/SecondaryAction must remain bound to [RMB].");
            }

            var gcr = GameCompositionRoot.Instance;
            var player = UnityEngine.Object.FindAnyObjectByType<CPlayerController>();
            var interactionAddon = player.GetComponent<InteractionAddon>();
            var pickupAddon = player.GetComponent<PickupAddon>();
            var camController = player.GetComponent<CCameraController>();
            var customerManager = UnityEngine.Object.FindAnyObjectByType<CustomerManager>();
            var repairBench = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>();

            Assert.IsNotNull(gcr);
            Assert.IsNotNull(player);
            Assert.IsNotNull(interactionAddon);
            Assert.IsNotNull(pickupAddon);
            Assert.IsNotNull(customerManager);
            Assert.IsNotNull(repairBench);

            Keyboard testKb = null;
            try
            {
                camController?.SetInputEnabled(false);

                testKb = InputSystem.AddDevice<Keyboard>();
                testKb.MakeCurrent();

                // 2. Spawn Day 1 box, place collider center on crosshair ray, verify [F] prompt, [E] ignored, [F] picks up and drops
                gcr.InitializeDay1StarterBoxes();
                yield return null;

                var frameBox = UnityEngine.Object.FindObjectsByType<DeliveryBox>()
                    .FirstOrDefault(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_FRAME_ID);
                Assert.IsNotNull(frameBox);
                StringAssert.StartsWith("[F]", frameBox.InteractionPromptText,
                    "BUG-004: DeliveryBox prompt must advertise [F] pickup key.");

                var cam = Camera.main;
                Assert.IsNotNull(cam);
                var vp = interactionAddon.ViewportCrosshairPosition;
                Ray ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));

                var rb = frameBox.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
                frameBox.transform.rotation = Quaternion.identity;

                var boxCollider = frameBox.GetComponentInChildren<Collider>();
                if (boxCollider != null)
                {
                    frameBox.transform.position += ray.GetPoint(1.0f) - boxCollider.bounds.center;
                }
                else
                {
                    frameBox.transform.position = ray.GetPoint(1.0f);
                }

                Physics.SyncTransforms();
                yield return null;

                Assert.AreSame(frameBox, interactionAddon.CurrentFocusedInteractable,
                    "Precondition: DeliveryBox must be focused by InteractionAddon raycast.");

                // Press [E] -> must NOT pick up DeliveryBox
                InputSystem.QueueStateEvent(testKb, new KeyboardState(Key.E));
                InputSystem.Update();
                InputSystem.QueueStateEvent(testKb, new KeyboardState());
                InputSystem.Update();
                Assert.IsNull(pickupAddon.HeldItem, "BUG-004: [E] must not pick up DeliveryBox.");

                // Press [F] -> picks up DeliveryBox
                InputSystem.QueueStateEvent(testKb, new KeyboardState(Key.F));
                InputSystem.Update();
                InputSystem.QueueStateEvent(testKb, new KeyboardState());
                InputSystem.Update();
                Assert.AreSame(frameBox, pickupAddon.HeldItem, "BUG-004: [F] must pick up focused DeliveryBox.");

                // Press [F] again -> drops DeliveryBox
                InputSystem.QueueStateEvent(testKb, new KeyboardState(Key.F));
                InputSystem.Update();
                InputSystem.QueueStateEvent(testKb, new KeyboardState());
                InputSystem.Update();
                Assert.IsNull(pickupAddon.HeldItem, "BUG-004: Pressing [F] while holding must drop DeliveryBox.");

                // 3. Open Repair Workbench (Day 1 C1 LooseScrew) while [E] is held -> must not charge or misfire on release
                interactionAddon.ClearFocus();
                customerManager.AutoTickInUpdate = false;
                Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
                customerManager.BeginOpenShopRoster();
                customerManager.Tick(11f);
                yield return null;

                var c1 = customerManager.ActiveCustomers.FirstOrDefault();
                Assert.IsNotNull(c1);
                c1.Workflow.DispatchToRepairBench(repairBench);
                repairBench.NotifyCustomerArrived(c1.gameObject);

                InputSystem.QueueStateEvent(testKb, new KeyboardState(Key.E));
                InputSystem.Update();
                repairBench.Interact(player.gameObject);

                var repairSession = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchSession>();
                Assert.IsNotNull(repairSession.DomainSession);
                Assert.AreEqual(DomainRepairTaskType.LooseScrew, repairSession.DomainSession.TaskType);
                Assert.AreEqual(RepairBenchSession.MAX_ATTEMPTS, repairSession.DomainSession.AttemptsRemaining);

                // Keep [E] held for a frame -> torque must stay at 0
                yield return null;
                Assert.AreEqual(0f, repairSession.DomainSession.TorqueProgress, 0.0001f,
                    "BUG-004: Holding the opening [E] key must not charge LooseScrew torque.");

                // Release [E] -> must clear latch without triggering a failed attempt
                InputSystem.QueueStateEvent(testKb, new KeyboardState());
                yield return null;
                Assert.IsTrue(repairSession.IsActive);
                Assert.AreEqual(0f, repairSession.DomainSession.TorqueProgress, 0.0001f);
                Assert.AreEqual(RepairBenchSession.MAX_ATTEMPTS, repairSession.DomainSession.AttemptsRemaining,
                    "BUG-004: Releasing the opening [E] key must not consume an attempt.");

                // Press [Q] -> cleanly cancels session
                InputSystem.QueueStateEvent(testKb, new KeyboardState(Key.Q));
                yield return null;
                InputSystem.QueueStateEvent(testKb, new KeyboardState());
                yield return null;
                Assert.IsFalse(repairSession.IsActive, "BUG-004: [Q] must cancel RepairWorkbenchSession.");
            }
            finally
            {
                if (camController != null)
                {
                    camController.SetInputEnabled(true);
                }

                if (testKb != null && testKb.added)
                {
                    InputSystem.RemoveDevice(testKb);
                }
            }
        }

        [UnityTest]
        public IEnumerator Given_CustomerAtDeskWithBowlAndPanel_When_InteractingWithEmptyHandsBoxAndGlasses_Then_ResolvesFocusGuardsWorldUiAndConsumesGlasses()
        {
            yield return LoadOpticalShopScene();

            var gcr = GameCompositionRoot.Instance;
            var player = UnityEngine.Object.FindAnyObjectByType<CPlayerController>();
            var interactionAddon = player.GetComponent<InteractionAddon>();
            var pickupAddon = player.GetComponent<PickupAddon>();
            var worldUiInteractor = player.GetComponent<UIWorldSpaceCrosshairInteractor>();
            var desk = UnityEngine.Object.FindAnyObjectByType<CustomerDeskStation>();
            var customerManager = UnityEngine.Object.FindAnyObjectByType<CustomerManager>();
            var repairBench = UnityEngine.Object.FindAnyObjectByType<RepairWorkbenchStation>();

            Assert.IsNotNull(gcr);
            Assert.IsNotNull(player);
            Assert.IsNotNull(interactionAddon);
            Assert.IsNotNull(pickupAddon);
            Assert.IsNotNull(worldUiInteractor);
            Assert.IsNotNull(desk);
            Assert.IsNotNull(desk.Bowl);
            Assert.IsNotNull(customerManager);
            Assert.IsNotNull(repairBench);

            var bowl = desk.Bowl;
            var areaDrop = bowl.GetComponent<AreaDropTargeter>();
            Assert.IsNotNull(areaDrop);

            Assert.IsFalse(bowl.UseProximityDetection,
                "BUG-005: BowlComponent must not steal focus via proximity.");
            Assert.IsFalse(areaDrop.UseProximityDetection,
                "BUG-005: AreaDropTargeter on Desk Bowl must not steal focus via proximity.");
            Assert.AreEqual(UiStringKeys.PromptDeskDropGlasses, bowl.InteractionPromptText,
                "BUG-005: Bowl prompt must match UiStringKeys.PromptDeskDropGlasses.");

            // Stock shelf, open shop, dispatch C1 to repair bench, and bring Day 1 C2 (Optical) to the Desk
            customerManager.AutoTickInUpdate = false;
            gcr.Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_FRAME_ID, InventoryPoolRules.DAY1_STARTER_FRAME_QTY);
            gcr.Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_LENS_ID, InventoryPoolRules.DAY1_STARTER_LENS_QTY);
            Assert.IsTrue(gcr.OpenShopUseCase.Execute().IsSuccess);
            customerManager.BeginOpenShopRoster();

            customerManager.Tick(11f);
            yield return null;
            var c1 = customerManager.ActiveCustomers.FirstOrDefault();
            Assert.IsNotNull(c1);
            c1.Workflow.DispatchToRepairBench(repairBench);

            customerManager.Tick(1f);
            yield return null;
            var c2 = customerManager.ActiveCustomers.FirstOrDefault(c => c != c1);
            Assert.IsNotNull(c2);

            desk.NotifyCustomerArrived(c2.gameObject);
            Assert.AreEqual(DeskInteractionMode.FrontDeskOrder, desk.CurrentMode);

            // Place a solid child collider of (Prb)Container2 directly on Camera.main's crosshair ray
            var cam = Camera.main;
            Assert.IsNotNull(cam);
            var vp = interactionAddon.ViewportCrosshairPosition;
            Ray ray = cam.ViewportPointToRay(new Vector3(vp.x, vp.y, 0f));

            var bowlCollider = bowl.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger);
            Assert.IsNotNull(bowlCollider, "Precondition: Desk Bowl must have an enabled solid collider.");

            desk.transform.position += ray.GetPoint(1.0f) - bowlCollider.bounds.center;
            Physics.SyncTransforms();
            yield return null;

            // 1. Empty hands looking directly at Bowl collider -> resolves parent CustomerDeskStation
            Assert.IsFalse(bowl.CanBeFocused(player.gameObject),
                "BUG-005: Bowl must not be focusable with empty hands.");
            Assert.IsFalse(areaDrop.CanBeFocused(player.gameObject),
                "BUG-005: AreaDropTargeter must yield focus to BowlComponent.");
            Assert.AreSame(desk, interactionAddon.CurrentFocusedInteractable,
                "BUG-005: Looking at non-focusable Bowl collider must resolve parent CustomerDeskStation.");
            Assert.AreEqual(UiStringKeys.PromptDeskConfirmOrder, desk.InteractionPromptText);

            // 2. Holding DeliveryBox -> Bowl/AreaDrop stay unfocusable, Desk keeps focus and does not swallow box
            gcr.InitializeDay1StarterBoxes();
            yield return null;
            var frameBox = UnityEngine.Object.FindObjectsByType<DeliveryBox>()
                .FirstOrDefault(b => b.ContainedItemId == InventoryPoolRules.DAY1_STARTER_FRAME_ID);
            Assert.IsNotNull(frameBox);

            pickupAddon.TryPickUp(frameBox);
            yield return null;

            Assert.AreSame(frameBox, pickupAddon.HeldItem);
            Assert.IsFalse(bowl.CanBeFocused(player.gameObject),
                "BUG-005: Bowl must not be focusable while holding a DeliveryBox.");
            Assert.IsFalse(areaDrop.CanBeFocused(player.gameObject),
                "BUG-005: AreaDropTargeter must not be focusable while holding a DeliveryBox.");
            Assert.AreSame(desk, interactionAddon.CurrentFocusedInteractable,
                "BUG-005: Desk must retain focus while player holds a DeliveryBox.");

            desk.Interact(player.gameObject);
            Assert.AreSame(frameBox, pickupAddon.HeldItem,
                "BUG-005: Interacting with Desk must not place a DeliveryBox into the Bowl.");
            Assert.AreEqual(0, bowl.Receptacle.OccupiedCount,
                "BUG-005: Bowl must remain empty after Desk interaction while holding a DeliveryBox.");

            pickupAddon.TransferItem();
            frameBox.gameObject.SetActive(false);

            // 3. World-space DeskRequestDisplay is strictly informational and interactor respects UiFocusService + Pause
            var deskPanelDoc = desk.GetComponentInChildren<UnityEngine.UIElements.UIDocument>(includeInactive: true);
            Assert.IsNotNull(deskPanelDoc, "Precondition: DeskPanelUIDocument should be instantiated under DeskStation.");
            var panelRoot = deskPanelDoc.rootVisualElement?.Q<UnityEngine.UIElements.VisualElement>("desk_panel_root");
            var actionBtn = deskPanelDoc.rootVisualElement?.Q<UnityEngine.UIElements.Button>("action_button");
            Assert.IsNotNull(panelRoot);
            Assert.IsNotNull(actionBtn);
            Assert.AreEqual(UnityEngine.UIElements.PickingMode.Ignore, panelRoot.pickingMode,
                "BUG-005: DeskRequestDisplay root must ignore crosshair picking.");
            Assert.AreEqual(UnityEngine.UIElements.PickingMode.Ignore, actionBtn.pickingMode,
                "BUG-005: DeskRequestDisplay action_button must ignore crosshair picking (no duplicate [E]).");

            Assert.IsTrue(worldUiInteractor.CanInteractWithWorldSpaceUi());
            var modalOwner = new object();
            gcr.UiFocusService.PushFocus(modalOwner, CInputHandler.InputState.UI);
            Assert.IsFalse(worldUiInteractor.CanInteractWithWorldSpaceUi(),
                "BUG-005: World-space UI interactor must be blocked while a UI modal holds focus.");
            gcr.UiFocusService.PopFocus(modalOwner);

            gcr.SetPaused(true);
            Assert.IsFalse(worldUiInteractor.CanInteractWithWorldSpaceUi(),
                "BUG-005: World-space UI interactor must be blocked while paused.");
            gcr.SetPaused(false);
            Assert.IsTrue(worldUiInteractor.CanInteractWithWorldSpaceUi());

            // 4. Return C2 to WaitingForGlasses at Desk; empty-handed [E] must not re-run FrontDeskOrder
            c2.Workflow.ReleaseAssignedStation();
            c2.Workflow.MarkSnellenTestCompleted();
            c2.Workflow.ReturnToDeskOrFallback(desk, null);
            yield return null;

            Assert.AreEqual(DeskInteractionMode.WaitingForGlasses, desk.CurrentMode);
            desk.Interact(player.gameObject);
            Assert.AreEqual(DeskInteractionMode.WaitingForGlasses, desk.CurrentMode,
                "BUG-005: Empty-handed [E] in WaitingForGlasses must not re-confirm FrontDeskOrder.");

            // 5. Hold matching GlassesItem -> Bowl focuses with unified prompt, keeps parent across frames, and consumes on checkout
            var glassesGo = new GameObject("TestFinishedGlasses");
            glassesGo.AddComponent<BoxCollider>();
            var glassesRb = glassesGo.AddComponent<Rigidbody>();
            glassesRb.isKinematic = true;
            var glasses = glassesGo.AddComponent<GlassesItem>();
            glasses.Initialize(new GlassesItemData(
                c2.Request.FrameItemId,
                c2.Request.LensItemId,
                c2.Request.ExpectedPrescriptionValue,
                isPerfectFit: true));

            pickupAddon.TryPickUp(glasses);
            yield return null;

            Assert.IsTrue(bowl.CanBeFocused(player.gameObject),
                "BUG-005: Bowl must be focusable when holding matching GlassesItem.");
            Assert.AreSame(bowl, interactionAddon.CurrentFocusedInteractable,
                "BUG-005: Looking at Bowl while holding matching GlassesItem must focus BowlComponent.");
            Assert.AreEqual(UiStringKeys.PromptDeskDropGlasses, bowl.InteractionPromptText);

            bowl.Interact(player.gameObject);
            Assert.IsNull(pickupAddon.HeldItem, "Delivering GlassesItem must clear PickupAddon.HeldItem.");

            // Wait two frames so ItemReceptacle.Update() verifies parent integrity
            yield return null;
            yield return null;

            Assert.AreEqual(1, bowl.Receptacle.OccupiedCount,
                "BUG-005: TransferItem must not unparent GlassesItem from Bowl.");
            Assert.AreEqual(DeskInteractionMode.CheckoutRegister, desk.CurrentMode,
                "Delivering matching glasses must advance Desk to CheckoutRegister mode.");

            var openRes = desk.OpenCheckoutRegister(forcedPayment: ForcedPaymentMethod.CardPos);
            Assert.IsTrue(openRes.IsSuccess);
            Assert.IsTrue(openRes.Value.StartPosApproval().IsSuccess);

            desk.TransactionManager.Tick(CashRegisterSession.POS_APPROVAL_DURATION_SECONDS + 0.1f);
            yield return null;

            Assert.AreEqual(0, bowl.Receptacle.OccupiedCount,
                "BUG-005: Completing checkout must clear the delivered Bowl slot.");
            Assert.IsTrue(glasses == null || !glassesGo.activeInHierarchy,
                "BUG-005: Completing checkout must consume and destroy the delivered GlassesItem.");
            Assert.IsInstanceOf<ExitSatisfiedState>(c2.CurrentState);
        }
    }
}