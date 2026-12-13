# 11 — Dialogue migration: CustomerDialogueController → clean dialogue presenter

Type: grilling
Status: resolved (executed 2026-12-11 — 17 step 9; checklist verified; compile clean + play-mode smoke, zero new errors)
Assignee: Claude (main session, 2026-12-09)
Blocked by: 02

## Question

Legacy: `CustomerDialogueController` (Blocks.Gameplay.Customers.Dialogue.Workflow, implements ICustomerDialogueService: CanFulfillStock, BuildDialogueData, ExecuteChoice) + `CustomerDialoguePresenter` (Assets/UI/Stations/DeskStation, 2 refs) + dialogue domain (CustomerDialogueCatalog, CustomerDialogueData, CustomerDialogueFormatter, DialogueActionType).

Clean side: `CustomerStateChangedDomainEvent` exists (Domain/Customers). Old doc's design: `CustomerDialoguePresenter` listens to CustomerStateChangedDomainEvent — NOT implemented.

Decide:

1. Does dialogue state live in the Customer aggregate (events drive presenter) or stay as a dialogue service port (ICustomerDialogueService → clean port)?
2. `ExecuteChoice(customer, DialogueActionType)` — what do the actions do (fulfill order, cancel, etc.)? Map to clean use cases or keep as service?
3. `CustomerDialoguePresenter` + `CustomerDialogueView` (Assets/UI) — clean presenter (subscribe to CustomerStateChangedDomainEvent) or legacy presenter with bridge?
4. CanFulfillStock — depends on inventory (08) and catalog (09); decide dependency order or stub during migration.

## Resolution (2026-12-09, grilling — user confirmed all)

Facts verified first: `CustomerDialogueController.Instance` has exactly 1 code consumer (`CustomerDialoguePresenter`); zero scene/prefab/asset serialized refs (dialogue components never serialized anywhere; catalog SO has no asset — runtime fallback defaults). `ICustomerDialogueService` port: implemented, zero consumers. `DialogueActionType` consumers: controller + data packet only. ExecuteChoice actions all mutate legacy FSM (NPCDispatchHandler, `TransitionTo<WaitingForGlassesState/ExitSatisfiedState/ExitAngryState>`). `CanFulfillStock` → `InventoryManager.Instance` (3 refs); `CustomerDialogueFormatter.ResolveItemName` → `EconomyManager.Instance.GetCatalogEntry` (facade quarantined by 09). `CustomerStateChangedDomainEvent` exists but carries only (customerId, prev, newState) — no request/mood; only clean consumer is CustomerAnimationAdapter. GDD has no dialogue system; D9 says orders generate only from in-stock SKUs.

### Decisions

1. **Service shape, not events.** Dialogue stays legacy-side: `CustomerDialogueController` survives as MonoBehaviour service (BuildDialogueData + ExecuteChoice called from `CustomerDialoguePresenter` on open). NO clean presenter, NO `CustomerStateChangedDomainEvent`-driven flow — old doc's design dead: event lacks request/mood, dialogue is player-opened ([E] at desk) + `DeskTransactionManager` auto-open, not state-change driven. `ICustomerDialogueService.cs` quarantined (dead port, zero consumers).

2. **`.Instance` dies in 11.** Controller drops static `.Instance`; presenter resolves via existing `FindFirstObjectByType<CustomerDialogueController>()` fallback (zero scene wiring needed — never serialized). GCR wiring rides 17 if needed.

3. **ExecuteChoice actions stay legacy FSM calls.** DispatchToExam/DispatchToRepair/AcceptCraftingOrder/DismissNoStock/DismissBusy untouched — FSM is legacy-side until 14; clean `TransitionCustomerStateUseCase` operates on the clean aggregate, not the MonoBehaviour. Action-migration rides 14.

4. **Stock/catalog deps ride 08+09, no stub.** `CanFulfillStock` rewires to `InventoryService` when 08 lands; `ResolveItemName` to `CatalogRegistry` when 09 lands. 08's checklist already names CustomerDialogueController as a rewire target. 11 itself changes no service calls.

5. **Stock gate kept.** Legacy shelf-stock gate (polite dismiss + tooltip) survives as-is; GDD D9 (spawn-side ExitNeutralState for out-of-stock orders) is extra defense — behavior alignment recorded as fog, not this ticket.

6. **Dialogue SO stays fallback-only.** `CustomerDialogueCatalog` has zero serialized asset; runtime defaults stand. No GCR wiring, no SO authoring in 11 — content, out of migration scope.

7. **Shortcuts + View untouched.** Presenter keeps hardcoded Alpha1/2/3 + Escape-close (`DialogueChoice.ShortcutKey` field already dead); `CustomerDialogueView`/`CustomerDialogue.uxml`/USS untouched — pure UI Toolkit rendering.

8. **Quarantine list: port only.** `ICustomerDialogueService.cs` → archive folder (excluded from runtime asmdefs). All other dialogue files (Catalog, Data, Formatter, Controller) survive — feature is live (desk interaction loop).

### 11 checklist (execution order)

1. `CustomerDialogueController`: remove `static Instance` property + Awake assignment; keep component, catalog fallback, CanFulfillStock, BuildDialogueData, BuildDialogueChoices, ExecuteChoice untouched.
2. `CustomerDialoguePresenter.Awake`: drop `.Instance` branch, keep `FindFirstObjectByType<CustomerDialogueController>()` (and null-guard).
3. Quarantine `ICustomerDialogueService.cs` to archive folder (18 decides path; mechanics per map quarantine policy).
4. Verify: dotnet build clean; TestScenes unaffected (no dialogue refs); main scene dialogue flow (open at desk → choices → dispatch) works.