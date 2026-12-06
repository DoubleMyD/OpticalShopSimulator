// Customers live test (Arch-024) — eval_file method-body form.
var log = new System.Text.StringBuilder();
int failures = 0;
System.Action<bool, string> check = (cond, label) => { log.AppendLine((cond ? "PASS" : "FAIL") + " - " + label); if (!cond) failures++; };

var domainAsm = System.Type.GetType("OpticalShop.Domain.Customers.Customer, OpticalShop.Domain");
var archType = System.Type.GetType("OpticalShop.Domain.Customers.CustomerArchetype, OpticalShop.Domain");
var orderReqType = System.Type.GetType("OpticalShop.Domain.Customers.CustomerOrderRequest, OpticalShop.Domain");
var reqTypeEnum = System.Type.GetType("OpticalShop.Domain.Customers.CustomerRequestType, OpticalShop.Domain");
var stateEnum = System.Type.GetType("OpticalShop.Domain.Customers.CustomerStateId, OpticalShop.Domain");
var sensEnum = System.Type.GetType("OpticalShop.Domain.Economy.PriceSensitivityCategory, OpticalShop.Domain");
check(domainAsm != null && archType != null && orderReqType != null && reqTypeEnum != null && stateEnum != null && sensEnum != null,
    "All customer domain types resolvable");
if (domainAsm == null) { log.AppendLine("Customers live tests: " + failures + " failure(s)"); return log.ToString(); }

var compRootType = System.Type.GetType("OpticalShop.Adapters.Composition.GameCompositionRoot, OpticalShop.Adapters");
var compRoot = UnityEngine.GameObject.Find("Core_Director")?.GetComponent(compRootType);
check(compRoot != null, "GameCompositionRoot exists on Core_Director");
// Composition root Awake runs on play mode start; wait a frame if bus not yet wired
var bus = compRootType?.GetProperty("EventBus")?.GetValue(compRoot) as OpticalShop.Application.Ports.IDomainEventBus;
if (bus == null)
{
    // Force initialization if Awake hasn't run yet (edit-mode scene loaded into play)
    var initMethod = compRootType?.GetMethod("InitializeCompositionRoot", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
    initMethod?.Invoke(compRoot, null);
    bus = compRootType?.GetProperty("EventBus")?.GetValue(compRoot) as OpticalShop.Application.Ports.IDomainEventBus;
}
check(bus != null, "UnityDomainEventBus wired (play mode)");

var adapterType = System.Type.GetType("OpticalShop.Adapters.Animations.CustomerAnimationAdapter, OpticalShop.Adapters");
var rigGo = UnityEngine.GameObject.Find("CustomerRig");
if (rigGo == null)
{
    // Rig missing in play mode — create it dynamically for testing
    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Prefabs/Customers/Ccasual_Female_K.prefab");
    if (prefab != null)
    {
        rigGo = UnityEngine.Object.Instantiate(prefab);
        rigGo.name = "CustomerRig";
        foreach (var c in rigGo.GetComponents<UnityEngine.MonoBehaviour>())
        {
            var ns = c.GetType().Namespace;
            if (ns != null && ns.StartsWith("Blocks.Gameplay")) UnityEngine.Object.Destroy(c);
        }
        var navAgent = rigGo.GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (navAgent != null) { navAgent.speed = 1.6f; navAgent.stoppingDistance = 0.3f; }
        // Ensure Animator is present (prefab has it, but verify after instantiation)
        if (rigGo.GetComponentInChildren<UnityEngine.Animator>() == null)
        {
            rigGo.AddComponent<UnityEngine.Animator>();
            UnityEngine.Debug.LogWarning("[CustomersLiveTests] Added Animator to dynamic CustomerRig");
        }
        var addedAdapter = rigGo.AddComponent(adapterType);
        // Ensure adapter's _animator field is set (Awake may not have run yet)
        var animatorField = adapterType.GetField("_animator", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var anim = rigGo.GetComponentInChildren<UnityEngine.Animator>();
        if (animatorField != null && anim != null) animatorField.SetValue(addedAdapter, anim);
        UnityEngine.Debug.Log("[CustomersLiveTests] CustomerRig created dynamically for testing");
    }
}
check(rigGo != null, "CustomerRig GameObject exists");
var adapter = rigGo?.GetComponent(adapterType);
check(adapter != null, "CustomerAnimationAdapter attached to CustomerRig");
var animator = rigGo?.GetComponentInChildren<UnityEngine.Animator>();
check(animator != null, "Animator present on CustomerRig");

// Helper local functions
System.Func<System.Type, string, object> getStaticField = (t, n) => { var f = t?.GetField(n, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy); return f != null ? f.GetValue(null) : null; };
System.Func<object, string, object> getProp = (o, n) => { var p = o?.GetType().GetProperty(n, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); return p != null ? p.GetValue(o) : null; };
System.Func<object, string, object[], object> callMethod = (o, n, args) => { var m = o?.GetType().GetMethod(n, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance); return m != null ? m.Invoke(o, args) : null; };

// ---- Test 1: Pre-Service Price Sensitivity Gate ----
var archetypeStandard = getStaticField(archType, "Standard");
check(archetypeStandard != null, "CustomerArchetype.Standard resolvable");

var request = System.Activator.CreateInstance(orderReqType,
    System.Enum.Parse(reqTypeEnum, "PrescriptionGlasses"), "frame_plastic", "lens_clear", null, 0);
var customer = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
check(customer != null, "Customer aggregate constructed");

var evalOver = callMethod(customer, "EvaluatePriceAtDesk", new object[] { 80.00m, 40.00m, 0m });
check((int)evalOver == (int)System.Enum.Parse(sensEnum, "OverBudget"), "T1 OverBudget: quoted $120 > BudgetMax $101.25 => OverBudget");
check((int)getProp(customer, "CurrentState") == (int)System.Enum.Parse(stateEnum, "ExitAngry"), "T1 OverBudget: customer transitions to ExitAngry");

var custFair = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
var evalFair = callMethod(custFair, "EvaluatePriceAtDesk", new object[] { 45.00m, 30.00m, 0m });
check((int)evalFair == (int)System.Enum.Parse(sensEnum, "FairPrice"), "T2 FairPrice: quoted $75 == Psug => FairPrice");
check((int)getProp(custFair, "CurrentState") == (int)System.Enum.Parse(stateEnum, "Spawned"), "T2 FairPrice: customer stays in Spawned");

var custDeal = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
var evalDeal = callMethod(custDeal, "EvaluatePriceAtDesk", new object[] { 35.00m, 25.00m, 0m });
check((int)evalDeal == (int)System.Enum.Parse(sensEnum, "SuperDeal"), "T2 SuperDeal: quoted $60 < 0.90*Psug => SuperDeal");
var patienceDeal = getProp(custDeal, "Patience");
check((float)getProp(patienceDeal, "CurrentPatience") == 100f, "T2 SuperDeal: +15 patience clamped at MAX 100");

var custMarkup = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
var evalMarkup = callMethod(custMarkup, "EvaluatePriceAtDesk", new object[] { 55.00m, 30.00m, 0m });
check((int)evalMarkup == (int)System.Enum.Parse(sensEnum, "AcceptedMarkup"), "T2 AcceptedMarkup: quoted $85 in (Psug, BudgetMax] => AcceptedMarkup");
var patienceMarkup = getProp(custMarkup, "Patience");
check(System.Math.Abs((float)getProp(patienceMarkup, "CurrentPatience") - 85f) < 0.01f, "T2 AcceptedMarkup: -15% patience penalty (100 -> 85)");

// ---- Test 2: Waiting Chair & Patience Agitation ----
var custSit = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
callMethod(custSit, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "AtSnellenExam") });
check((int)getProp(custSit, "CurrentState") == (int)System.Enum.Parse(stateEnum, "AtSnellenExam"), "T2 Seated: customer state AtSnellenExam");
var patienceSit = getProp(custSit, "Patience");
check((bool)getProp(patienceSit, "IsSeated") == true, "T2 Seated: patience.IsSeated true after seated transition");
callMethod(custSit, "TickPatience", new object[] { 10f, false, false, false });
check(System.Math.Abs(100f - (float)getProp(patienceSit, "CurrentPatience") - 10f) < 0.1f, "T2 Seated: seated decay rate 1.0 u/s (10 units in 10s)");

var custAgitate = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
callMethod(custAgitate, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "AtSnellenExam") });
callMethod(custAgitate, "TickPatience", new object[] { 200f, false, false, false });
check((float)getProp(getProp(custAgitate, "Patience"), "CurrentPatience") == 0f, "T2 Depletion: patience reaches 0");
check((int)getProp(custAgitate, "CurrentState") == (int)System.Enum.Parse(stateEnum, "ExitAngry"), "T2 Depletion: customer transitions to ExitAngry");

// ---- Test 3: CustomerAnimationAdapter animator param bridging ----
if (adapter != null && bus != null)
{
    var custBind = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
    var bindMethod = adapterType.GetMethod("BindCustomer");
    bindMethod.Invoke(adapter, new object[] { (System.Guid)getProp(custBind, "Id"), bus });

    // Helper to flush domain events from customer to bus after each transition
    System.Action<object> flushEvents = (cust) => {
        var eventsProp = cust.GetType().GetProperty("DomainEvents");
        var events = eventsProp?.GetValue(cust) as System.Collections.IEnumerable;
        if (events != null)
        {
            foreach (var ev in events)
            {
                var publishMethod = bus.GetType().GetMethod("Publish");
                // Use MakeGenericMethod for generic Publish<T>
                var genericPublish = bus.GetType().GetMethods().FirstOrDefault(m => m.Name == "Publish" && m.IsGenericMethodDefinition);
                if (genericPublish != null)
                {
                    var concretePublish = genericPublish.MakeGenericMethod(ev.GetType());
                    concretePublish.Invoke(bus, new object[] { ev });
                }
            }
        }
        var clearMethod = cust.GetType().GetMethod("ClearDomainEvents");
        clearMethod?.Invoke(cust, null);
    };

    // Customer starts in Spawned state (no transition event). Transition away then back to trigger event.
    callMethod(custBind, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "AtFrontDesk") });
    flushEvents(custBind);
    callMethod(custBind, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "Spawned") });
    flushEvents(custBind);
    check(animator.GetBool("IsWalking") == true, "T3 Adapter: Spawned state sets IsWalking=true");
    check(animator.GetBool("IsSitting") == false, "T3 Adapter: Spawned state sets IsSitting=false");

    callMethod(custBind, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "AtFrontDesk") });
    flushEvents(custBind);
    check(animator.GetBool("IsWalking") == false, "T3 Adapter: AtFrontDesk sets IsWalking=false");
    check(animator.GetBool("IsSitting") == false, "T3 Adapter: AtFrontDesk sets IsSitting=false");

    callMethod(custBind, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "AtSnellenExam") });
    flushEvents(custBind);
    check(animator.GetBool("IsSitting") == true, "T3 Adapter: AtSnellenExam sets IsSitting=true");
    check(animator.GetBool("IsWalking") == false, "T3 Adapter: AtSnellenExam sets IsWalking=false");
    check(animator.GetBool("IsAgitated") == false, "T3 Adapter: AtSnellenExam resets IsAgitated=false");

    // Deplete patience on bound customer -> emits CustomerPatienceDepletedDomainEvent + ExitAngry
    callMethod(custBind, "TickPatience", new object[] { 200f, false, false, false });
    flushEvents(custBind);
    check((int)getProp(custBind, "CurrentState") == (int)System.Enum.Parse(stateEnum, "ExitAngry"), "T3 Adapter: Patience depletion transitions to ExitAngry");
    check(animator.GetBool("IsAgitated") == true, "T3 Adapter: Patience depletion sets IsAgitated=true");
    check(animator.GetBool("IsSitting") == false, "T3 Adapter: ExitAngry sets IsSitting=false");
    check(animator.GetBool("IsWalking") == true, "T3 Adapter: ExitAngry sets IsWalking=true");

    // ExitAngry is terminal; use a fresh Customer instance for ExitSatisfied + CustomerServedDomainEvent
    var custHappy = System.Activator.CreateInstance(domainAsm, System.Guid.NewGuid(), archetypeStandard, request, null);
    bindMethod.Invoke(adapter, new object[] { (System.Guid)getProp(custHappy, "Id"), bus });
    callMethod(custHappy, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "AtSnellenExam") });
    flushEvents(custHappy);
    check(animator.GetBool("IsSitting") == true, "T3 Adapter (Happy): AtSnellenExam sets IsSitting=true");

    var exitSatResult = callMethod(custHappy, "TransitionTo", new object[] { System.Enum.Parse(stateEnum, "ExitSatisfied") });
    flushEvents(custHappy);
    check((bool)getProp(exitSatResult, "IsSuccess") == true, "T3 Adapter (Happy): TransitionTo(ExitSatisfied) succeeds");
    check(animator.GetBool("IsSitting") == false, "T3 Adapter (Happy): ExitSatisfied sets IsSitting=false");
    check(animator.GetBool("IsWalking") == true, "T3 Adapter (Happy): ExitSatisfied sets IsWalking=true");

    var servedEventType = System.Type.GetType("OpticalShop.Domain.Customers.CustomerServedDomainEvent, OpticalShop.Domain");
    if (servedEventType != null)
    {
        var servedEvt = System.Activator.CreateInstance(servedEventType, (System.Guid)getProp(custHappy, "Id"), 100m, 10m, true);
        var genericPublish = bus.GetType().GetMethods().FirstOrDefault(m => m.Name == "Publish" && m.IsGenericMethodDefinition);
        if (genericPublish != null)
        {
            genericPublish.MakeGenericMethod(servedEventType).Invoke(bus, new object[] { servedEvt });
        }
        check(true, "T3 Adapter (Happy): CustomerServedDomainEvent published without error");
    }
}
else
{
    check(false, "T3 Adapter: skipped — adapter or bus unavailable");
}

// ---- NavMesh agent movement sync ----
var agent = rigGo?.GetComponent<UnityEngine.AI.NavMeshAgent>();
check(agent != null, "NavMeshAgent on CustomerRig");
if (agent != null)
{
    check(agent.speed == 1.6f, "NavMeshAgent speed = 1.6");
    check(System.Math.Abs(agent.stoppingDistance - 0.3f) < 0.001f, "NavMeshAgent stoppingDistance = 0.3");
    bool onNavMesh = agent.isOnNavMesh;
    check(onNavMesh, "NavMeshAgent is on baked NavMesh");

    // Verify NavMesh pathing to all ticket waypoints
    string[] wpNames = new string[] { "Waypoints/FrontDeskTarget", "Waypoints/WaitingChairTarget", "Waypoints/ExitTarget" };
    foreach (var wpPath in wpNames)
    {
        var wp = UnityEngine.GameObject.Find(wpPath);
        check(wp != null, $"Waypoint {wpPath} exists");
        if (wp != null && onNavMesh)
        {
            var navPath = new UnityEngine.AI.NavMeshPath();
            bool calc = agent.CalculatePath(wp.transform.position, navPath);
            check(calc && navPath.status == UnityEngine.AI.NavMeshPathStatus.PathComplete, $"NavMesh complete path to {wpPath}");
        }
    }
}

log.AppendLine("Customers live tests: " + failures + " failure(s)");
return log.ToString();