using System.Collections;
using System.Linq;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.UI.BoxInterface;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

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
    }
}