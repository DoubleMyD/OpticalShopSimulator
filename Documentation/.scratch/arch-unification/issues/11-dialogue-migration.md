# 11 — Dialogue migration: CustomerDialogueController → clean dialogue presenter

Type: grilling
Status: open
Blocked by: 02

## Question

Legacy: `CustomerDialogueController` (Blocks.Gameplay.Customers.Dialogue.Workflow, implements ICustomerDialogueService: CanFulfillStock, BuildDialogueData, ExecuteChoice) + `CustomerDialoguePresenter` (Assets/UI/Stations/DeskStation, 2 refs) + dialogue domain (CustomerDialogueCatalog, CustomerDialogueData, CustomerDialogueFormatter, DialogueActionType).

Clean side: `CustomerStateChangedDomainEvent` exists (Domain/Customers). Old doc's design: `CustomerDialoguePresenter` listens to CustomerStateChangedDomainEvent — NOT implemented.

Decide:

1. Does dialogue state live in the Customer aggregate (events drive presenter) or stay as a dialogue service port (ICustomerDialogueService → clean port)?
2. `ExecuteChoice(customer, DialogueActionType)` — what do the actions do (fulfill order, cancel, etc.)? Map to clean use cases or keep as service?
3. `CustomerDialoguePresenter` + `CustomerDialogueView` (Assets/UI) — clean presenter (subscribe to CustomerStateChangedDomainEvent) or legacy presenter with bridge?
4. CanFulfillStock — depends on inventory (08) and catalog (09); decide dependency order or stub during migration.

## Answer

<!-- resolution recorded here -->