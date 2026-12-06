// Laptop Hub live test (Arch-026) — eval_file method-body form.
var log = new System.Text.StringBuilder();
int failures = 0;
System.Action<bool, string> check = (cond, label) => { log.AppendLine((cond ? "PASS" : "FAIL") + " - " + label); if (!cond) failures++; };

var compRoot = OpticalShop.Adapters.Composition.GameCompositionRoot.Instance;
check(compRoot != null, "GameCompositionRoot.Instance active in Play mode");
if (compRoot == null) { log.AppendLine($"LaptopHub live tests: {failures} failure(s)"); return log.ToString(); }

var uiGo = UnityEngine.GameObject.Find("[UI_LaptopHub]");
check(uiGo != null, "[UI_LaptopHub] GameObject exists");
var uiDoc = uiGo?.GetComponent<UnityEngine.UIElements.UIDocument>();
var hub = uiGo?.GetComponent<OpticalShop.Adapters.UI.LaptopHubViewAdapter>();
check(uiDoc != null && uiDoc.rootVisualElement != null, "UIDocument & rootVisualElement active");
check(hub != null, "LaptopHubViewAdapter attached");
if (uiDoc == null || hub == null) { log.AppendLine($"LaptopHub live tests: {failures} failure(s)"); return log.ToString(); }

var root = uiDoc.rootVisualElement;
var hubContainer = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.VisualElement>(root, "laptop-hub-container");
check(hubContainer != null, "UXML laptop-hub-container found");

// Ensure sufficient funds & reputation level (Lv2+) for testing all tabs cleanly
var wallet = compRoot.WalletRepository.GetWallet();
if (wallet.Balance < 2000m)
{
    wallet.Credit(2000m, (OpticalShop.Domain.Economy.TransactionType)0, "Test seed");
    compRoot.WalletRepository.SaveWallet(wallet);
}
var rep = compRoot.ReputationRepository.GetReputationEngine();
if (rep.CurrentLevel < 2)
{
    rep.AddXP(500, "Test seed Lv2");
    compRoot.ReputationRepository.SaveReputationEngine(rep);
}

// 1. Open / Close visibility
check(hub.IsVisible == false, "Hub starts hidden on Start()");
hub.OpenHub();
check(hub.IsVisible == true, "OpenHub() sets IsVisible=true");
hub.CloseHub();
check(hub.IsVisible == false, "CloseHub() sets IsVisible=false");
hub.OpenHub();
check(hub.IsVisible == true, "OpenHub() re-opens hub");

// 2. Header labels populated
var lblCash = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "hub-cash-balance");
var lblRep = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "hub-reputation-level");
check(lblCash != null && lblCash.text.Contains("$"), $"Header cash populated: '{lblCash?.text}'");
check(lblRep != null && lblRep.text.Contains("LIV."), $"Header rep populated: '{lblRep?.text}'");

// 3. Tab switching across all 5 tabs
var presenterField = typeof(OpticalShop.Adapters.UI.LaptopHubViewAdapter).GetField("_presenter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var presenter = presenterField?.GetValue(hub) as OpticalShop.Application.UI.LaptopHubPresenter;
check(presenter != null, "LaptopHubPresenter wired");

string[] pageNames = new string[] { "tab-page-pricing", "tab-page-stock", "tab-page-finance", "tab-page-rival", "tab-page-upgrades" };
for (int i = 0; i < 5; i++)
{
    presenter?.SwitchTab((OpticalShop.Application.UI.LaptopTab)i);
    var page = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.VisualElement>(root, pageNames[i]);
    bool isShown = page != null && page.style.display == UnityEngine.UIElements.DisplayStyle.Flex;
    check(isShown, $"SwitchTab({(OpticalShop.Application.UI.LaptopTab)i}) shows {pageNames[i]}");
}

// 4. Tab 1: Pricing Matrix
presenter?.SwitchTab(OpticalShop.Application.UI.LaptopTab.PriceMatrix);
var priceScroll = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(root, "price-matrix-scroll");
check(priceScroll != null && priceScroll.childCount > 0, $"T1 Pricing: rendered {priceScroll?.childCount} items");
var firstPriceField = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.TextField>(priceScroll);
check(firstPriceField != null, "T1 Pricing: TextField present for price adjustment");
if (firstPriceField != null)
{
    firstPriceField.value = 99.00m.ToString("F2");
    var priceFeedback = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "price-matrix-feedback");
    check(priceFeedback != null && !string.IsNullOrEmpty(priceFeedback.text), $"T1 Pricing: feedback updated ('{priceFeedback?.text}')");
}

// 5. Tab 2: Stock & Supplies
presenter?.SwitchTab(OpticalShop.Application.UI.LaptopTab.StockAndSupplies);
var stockScroll = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(root, "stock-supplies-scroll");
check(stockScroll != null && stockScroll.childCount > 0, $"T2 Stock: rendered {stockScroll?.childCount} catalog items");
var firstQtyField = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.IntegerField>(stockScroll);
check(firstQtyField != null, "T2 Stock: unlocked IntegerField present");
decimal balBeforeOrder = compRoot.WalletRepository.GetWallet().Balance;
if (firstQtyField != null)
{
    firstQtyField.value = 2;
    var summaryLbl = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "lbl-order-summary");
    var submitBtn = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Button>(root, "btn-submit-order");
    check(summaryLbl != null && !summaryLbl.text.Contains("$0.00"), $"T2 Stock: order summary updated ('{summaryLbl?.text}')");
    check(submitBtn != null && submitBtn.enabledSelf, "T2 Stock: submit order button enabled");

    // Invoke presenter.SubmitOrder() directly (UI Toolkit Button.clicked is internal/ClickEvent-driven)
    var stockAdapter = uiGo.GetComponent<OpticalShop.Adapters.UI.Tabs.StockSuppliesTabViewAdapter>();
    var stockPres = typeof(OpticalShop.Adapters.UI.Tabs.StockSuppliesTabViewAdapter).GetField("_presenter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(stockAdapter) as OpticalShop.Application.UI.Tabs.StockSuppliesTabPresenter;
    stockPres?.SubmitOrder();
    decimal balAfterOrder = compRoot.WalletRepository.GetWallet().Balance;
    check(balAfterOrder < balBeforeOrder, $"T2 Stock: wallet deducted after order ({balBeforeOrder} -> {balAfterOrder})");
}

// 6. Tab 3: Financial Reports
presenter?.SwitchTab(OpticalShop.Application.UI.LaptopTab.FinancialReports);
var lblDay = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "report-day");
var lblNet = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "report-net-profit");
var txScroll = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(root, "report-tx-scroll");
check(lblDay != null && lblDay.text.Contains("Giorno"), $"T3 Finance: day label rendered ('{lblDay?.text}')");
check(lblNet != null && lblNet.text.Contains("$"), $"T3 Finance: net profit rendered ('{lblNet?.text}')");
check(txScroll != null && txScroll.childCount > 0, $"T3 Finance: {txScroll?.childCount} recent transaction(s) rendered");

// 7. Tab 4: Rival Sabotage Intel
presenter?.SwitchTab(OpticalShop.Application.UI.LaptopTab.RivalIntel);
var pbVitality = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ProgressBar>(root, "rival-vitality-pb");
var rivalScroll = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(root, "rival-operations-scroll");
check(pbVitality != null && System.Math.Abs(pbVitality.value - 100f) < 0.01f, $"T4 Rival: vitality starts at 100% ({pbVitality?.value})");
check(rivalScroll != null && rivalScroll.childCount > 0, $"T4 Rival: rendered {rivalScroll?.childCount} sabotage operations");

var rivalAdapter = uiGo.GetComponent<OpticalShop.Adapters.UI.Tabs.RivalIntelTabViewAdapter>();
var rivalPres = typeof(OpticalShop.Adapters.UI.Tabs.RivalIntelTabViewAdapter).GetField("_presenter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(rivalAdapter) as OpticalShop.Application.UI.Tabs.RivalIntelTabPresenter;
decimal balBeforeSabotage = compRoot.WalletRepository.GetWallet().Balance;
// Launch level-2 sabotage operation (SprayPaintFacade)
rivalPres?.HandleLaunchSabotage(OpticalShop.Domain.Economy.SabotageType.SprayPaintFacade);
decimal balAfterSabotage = compRoot.WalletRepository.GetWallet().Balance;
float vitAfter = compRoot.RivalRepository.GetRivalShop().Vitality;
var rivalFeedback = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "rival-feedback");
check(balAfterSabotage < balBeforeSabotage, $"T4 Rival: sabotage deducted wallet ({balBeforeSabotage} -> {balAfterSabotage}), feedback='{rivalFeedback?.text}'");
check(vitAfter < 100f || (rivalFeedback != null && !string.IsNullOrEmpty(rivalFeedback.text)), $"T4 Rival: vitality={vitAfter}%, feedback='{rivalFeedback?.text}'");

// 8. Tab 5: Shop Upgrades
presenter?.SwitchTab(OpticalShop.Application.UI.LaptopTab.ShopUpgrades);
var upgradesScroll = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.ScrollView>(root, "upgrades-scroll");
check(upgradesScroll != null && upgradesScroll.childCount > 0, $"T5 Upgrades: rendered {upgradesScroll?.childCount} upgrade cards");
var upgradesAdapter = uiGo.GetComponent<OpticalShop.Adapters.UI.Tabs.ShopUpgradesTabViewAdapter>();
var upgradesPres = typeof(OpticalShop.Adapters.UI.Tabs.ShopUpgradesTabViewAdapter).GetField("_presenter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(upgradesAdapter) as OpticalShop.Application.UI.Tabs.ShopUpgradesTabPresenter;
var upgradesList = upgradesPres?.GetType().GetMethod("Refresh", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
// Purchase an affordable level-2 upgrade via presenter
decimal balBeforeUpgrade = compRoot.WalletRepository.GetWallet().Balance;
upgradesPres?.PurchaseUpgrade("upgrade_cutter_carbide", 450.00m);
decimal balAfterUpgrade = compRoot.WalletRepository.GetWallet().Balance;
var upgradeFeedback = UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(root, "upgrades-feedback");
check(balAfterUpgrade < balBeforeUpgrade || (upgradeFeedback != null && !string.IsNullOrEmpty(upgradeFeedback.text)), $"T5 Upgrades: purchase processed ({balBeforeUpgrade} -> {balAfterUpgrade}), feedback='{upgradeFeedback?.text}'");

hub.CloseHub();
log.AppendLine($"LaptopHub live tests: {failures} failure(s)");
return log.ToString();
