using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Application.UI.Tabs
{
    public class ShopUpgradesTabPresenter
    {
        private readonly IShopUpgradesTabView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IRivalShopRepository _rivalRepository;
        private readonly PurchaseBuyoutDeedUseCase _purchaseBuyoutUseCase;
        private readonly Action _onStateChanged;

        public bool IsLimitedMode => _dayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;

        public ShopUpgradesTabPresenter(
            IShopUpgradesTabView view,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository,
            IShopProgressionRepository progressionRepository,
            IDayCycleRepository dayCycleRepository = null,
            IRivalShopRepository rivalRepository = null,
            PurchaseBuyoutDeedUseCase purchaseBuyoutUseCase = null,
            Action onStateChanged = null)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
            _progressionRepository = progressionRepository ?? throw new ArgumentNullException(nameof(progressionRepository));
            _dayCycleRepository = dayCycleRepository;
            _rivalRepository = rivalRepository;
            _purchaseBuyoutUseCase = purchaseBuyoutUseCase;
            _onStateChanged = onStateChanged;
        }

        public void Initialize()
        {
            RefreshView();
        }

        public void RefreshView()
        {
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var progression = _progressionRepository.GetProgression();
            bool isLimited = IsLimitedMode;

            var list = new List<ShopUpgradeCardViewModel>();
            foreach (var def in ShopUpgradeCatalog.AllDefinitions)
            {
                bool isExtraShelf = string.Equals(def.Id, ShopUpgradeCatalog.ExtraShelfId, StringComparison.Ordinal);
                int purchasedCount = isExtraShelf
                    ? progression.PurchasedExtraShelfCount
                    : (progression.HasUpgrade(def.Id) ? 1 : 0);
                bool isPurchased = isExtraShelf
                    ? !progression.CanPurchaseExtraShelf
                    : progression.HasUpgrade(def.Id);

                bool prereqMet = string.IsNullOrEmpty(def.PrerequisiteUpgradeId) || progression.HasUpgrade(def.PrerequisiteUpgradeId);
                bool repMet = rep.CurrentLevel >= def.RequiredRepLevel;
                bool isUnlocked = repMet && prereqMet;
                bool canAfford = wallet.CanAfford(def.Cost);

                string prereqTitle = string.Empty;
                if (!string.IsNullOrEmpty(def.PrerequisiteUpgradeId) && ShopUpgradeCatalog.TryGetDefinition(def.PrerequisiteUpgradeId, out var prereqDef))
                {
                    prereqTitle = prereqDef.Title;
                }

                string statusNote = string.Empty;
                if (!repMet)
                {
                    statusNote = string.Format(UiStringKeys.UpgradesRepRequiredFormat, def.RequiredRepLevel);
                }
                else if (!prereqMet)
                {
                    statusNote = UiStringKeys.UpgradesPrerequisiteRequired;
                }
                else if (isExtraShelf)
                {
                    statusNote = string.Format(UiStringKeys.UpgradesShelfCountFormat, progression.TotalShelfUnits, ShopProgressionState.MAX_SHELF_UNITS);
                }

                list.Add(new ShopUpgradeCardViewModel
                {
                    UpgradeId = def.Id,
                    Title = def.Title,
                    Description = def.Description,
                    Category = def.Category.ToString(),
                    Cost = def.Cost,
                    RequiredLevel = def.RequiredRepLevel,
                    IsUnlocked = isUnlocked,
                    IsPurchased = isPurchased,
                    CanAfford = canAfford,
                    IsLimitedMode = isLimited,
                    CanExecute = !isLimited && isUnlocked && canAfford && !isPurchased,
                    PrerequisiteTitle = prereqTitle,
                    StatusNote = statusNote,
                    PurchasedCount = purchasedCount,
                    MaxPurchaseCount = def.MaxPurchaseCount
                });
            }

            if (_purchaseBuyoutUseCase != null && _rivalRepository != null)
            {
                var rival = _rivalRepository.GetRivalShop();
                bool buyoutComplete = rival.BuyoutComplete || progression.BuyoutComplete;
                bool repMet = rep.CurrentLevel >= RivalShop.COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL;
                bool vitalityZero = rival.Vitality <= 0.0f;
                bool unlocked = repMet && vitalityZero;
                bool canAfford = wallet.CanAfford(RivalShop.COMMERCIAL_BUYOUT_PRICE);

                string statusNote = string.Empty;
                if (buyoutComplete)
                {
                    statusNote = UiStringKeys.RivalBuyoutCompletedTag;
                }
                else if (!repMet)
                {
                    statusNote = UiStringKeys.UpgradesBuyoutLockedLevel;
                }
                else if (!vitalityZero)
                {
                    statusNote = UiStringKeys.UpgradesBuyoutLockedVitality;
                }

                list.Add(new ShopUpgradeCardViewModel
                {
                    UpgradeId = ShopUpgradeCatalog.CommercialBuyoutDeedId,
                    Title = UiStringKeys.RivalPurchaseBuyoutButton,
                    Description = UiStringKeys.RivalStateBankrupt,
                    Category = "CommercialBuyout",
                    Cost = RivalShop.COMMERCIAL_BUYOUT_PRICE,
                    RequiredLevel = RivalShop.COMMERCIAL_BUYOUT_REQUIRED_REP_LEVEL,
                    IsUnlocked = unlocked,
                    IsPurchased = buyoutComplete,
                    CanAfford = canAfford,
                    IsLimitedMode = isLimited,
                    CanExecute = !isLimited && unlocked && canAfford && !buyoutComplete,
                    StatusNote = statusNote,
                    PurchasedCount = buyoutComplete ? 1 : 0,
                    MaxPurchaseCount = 1
                });
            }

            _view.SetShopStatus(
                progression.StoreCustomerCap,
                progression.TotalShelfUnits,
                ShopProgressionState.MAX_SHELF_UNITS,
                wallet.OutstandingCreditDebt,
                wallet.Balance,
                isLimited);
            _view.RenderUpgrades(list);
        }

        public void PurchaseUpgrade(string upgradeId, decimal _ = 0m)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            if (string.Equals(upgradeId, ShopUpgradeCatalog.CommercialBuyoutDeedId, StringComparison.Ordinal))
            {
                PurchaseBuyoutDeed();
                return;
            }

            if (!ShopUpgradeCatalog.TryGetDefinition(upgradeId, out var def))
            {
                _view.ShowFeedback($"Unknown upgrade '{upgradeId}'.", isError: true);
                return;
            }

            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();
            var progression = _progressionRepository.GetProgression();

            bool isExtraShelf = string.Equals(def.Id, ShopUpgradeCatalog.ExtraShelfId, StringComparison.Ordinal);
            if (isExtraShelf ? !progression.CanPurchaseExtraShelf : progression.HasUpgrade(def.Id))
            {
                _view.ShowFeedback(UiStringKeys.UpgradesAlreadyInstalled, isError: true);
                return;
            }

            if (rep.CurrentLevel < def.RequiredRepLevel)
            {
                _view.ShowFeedback(string.Format(UiStringKeys.UpgradesRepRequiredFormat, def.RequiredRepLevel), isError: true);
                return;
            }

            if (!string.IsNullOrEmpty(def.PrerequisiteUpgradeId) && !progression.HasUpgrade(def.PrerequisiteUpgradeId))
            {
                _view.ShowFeedback(UiStringKeys.UpgradesPrerequisiteRequired, isError: true);
                return;
            }

            if (!wallet.CanAfford(def.Cost))
            {
                _view.ShowFeedback(string.Format(UiStringKeys.UpgradesInsufficientFundsFormat, def.Cost, wallet.Balance), isError: true);
                return;
            }

            var debitRes = wallet.Debit(def.Cost, def.TransactionType, $"Upgrade purchase: {def.Title}");
            if (debitRes.IsFailure)
            {
                _view.ShowFeedback(debitRes.Error, isError: true);
                return;
            }

            if (isExtraShelf)
            {
                progression.TryUnlockNextExtraShelf();
            }
            else
            {
                progression.UnlockUpgrade(def.Id);

                // GDD §§6, 13, 20.1: Lounge (+2 seats -> 6 cap), Luxury Sofa (+2 seats -> 8 cap)
                if (string.Equals(def.Id, ShopUpgradeCatalog.SeatingLoungeId, StringComparison.Ordinal))
                {
                    progression.SetSeatingExpansions(Math.Max(progression.SeatingExpansions, 1));
                }
                else if (string.Equals(def.Id, ShopUpgradeCatalog.SeatingLuxurySofaId, StringComparison.Ordinal))
                {
                    progression.SetSeatingExpansions(ShopProgressionState.MAX_SEATING_EXPANSIONS);
                }

                // GDD §§10, 17 (D14): Cutter T2/T3 machine purchase includes first Carbide/Diamond head
                if (ShopUpgradeCatalog.TryGetGrantedCutterHeadType(def.Id, out var grantedHeadType))
                {
                    progression.AddSpareCutterHead(new TestinaHead(grantedHeadType));
                }
            }

            _walletRepository.SaveWallet(wallet);
            _progressionRepository.SaveProgression(progression);

            RefreshView();
            _onStateChanged?.Invoke();
            _view.ShowFeedback(UiStringKeys.UpgradesInstalledFeedback, isError: false);
        }

        public void PurchaseBuyoutDeed()
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            if (_purchaseBuyoutUseCase == null)
                return;

            var result = _purchaseBuyoutUseCase.Execute();
            if (result.IsFailure)
            {
                _view.ShowFeedback(result.Error, isError: true);
                return;
            }

            RefreshView();
            _onStateChanged?.Invoke();
            _view.ShowFeedback(result.Value.Message, isError: false);
        }

        public void RepayCreditDebt(decimal amount)
        {
            if (IsLimitedMode)
            {
                _view.ShowFeedback(UiStringKeys.LaptopLimitedModeActionBlocked, isError: true);
                return;
            }

            var wallet = _walletRepository.GetWallet();
            if (wallet.OutstandingCreditDebt <= 0m)
            {
                _view.ShowFeedback(UiStringKeys.StockNoDebtToRepay, isError: true);
                return;
            }

            decimal targetAmount = Math.Min(amount, wallet.OutstandingCreditDebt);
            if (!wallet.CanAfford(targetAmount))
            {
                _view.ShowFeedback(string.Format(UiStringKeys.StockInsufficientFundsForDebtFormat, targetAmount, wallet.Balance), isError: true);
                return;
            }

            var res = wallet.RepayCreditDebt(targetAmount);
            if (res.IsFailure)
            {
                _view.ShowFeedback(res.Error, isError: true);
                return;
            }

            _walletRepository.SaveWallet(wallet);
            RefreshView();
            _onStateChanged?.Invoke();
            _view.ShowFeedback(string.Format(UiStringKeys.StockDebtRepaidFormat, targetAmount, wallet.OutstandingCreditDebt), isError: false);
        }

        public void RepayMaxAffordableCreditDebt()
        {
            var wallet = _walletRepository.GetWallet();
            if (wallet.OutstandingCreditDebt <= 0m)
            {
                RepayCreditDebt(0m);
                return;
            }

            decimal maxAffordable = Math.Min(wallet.Balance, wallet.OutstandingCreditDebt);
            if (maxAffordable <= 0m)
            {
                _view.ShowFeedback(string.Format(UiStringKeys.StockInsufficientFundsForDebtFormat, wallet.OutstandingCreditDebt, wallet.Balance), isError: true);
                return;
            }

            RepayCreditDebt(maxAffordable);
        }
    }
}
