using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI.Tabs
{
    public class ShopUpgradesTabPresenter
    {
        private readonly IShopUpgradesTabView _view;
        private readonly IWalletRepository _walletRepository;
        private readonly IReputationRepository _reputationRepository;
        private readonly HashSet<string> _purchasedUpgrades = new HashSet<string>();

        public ShopUpgradesTabPresenter(
            IShopUpgradesTabView view,
            IWalletRepository walletRepository,
            IReputationRepository reputationRepository)
        {
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _walletRepository = walletRepository;
            _reputationRepository = reputationRepository;
        }

        public void Initialize(IEnumerable<string> purchasedUpgradeIds = null)
        {
            if (purchasedUpgradeIds != null)
            {
                foreach (var id in purchasedUpgradeIds) _purchasedUpgrades.Add(id);
            }
            RefreshView();
        }

        public void RefreshView()
        {
            var wallet = _walletRepository.GetWallet();
            var rep = _reputationRepository.GetReputationEngine();

            var list = new List<ShopUpgradeCardViewModel>
            {
                new ShopUpgradeCardViewModel
                {
                    UpgradeId = "upgrade_cutter_carbide",
                    Title = "Lens Cutter T2 (Motore Rinforzato)",
                    Description = "Sblocca taglio montature in metallo e lenti blue-cut. Riduce usura del mandrino.",
                    Cost = 450.00m,
                    RequiredLevel = 2,
                    IsUnlocked = rep.CurrentLevel >= 2,
                    IsPurchased = _purchasedUpgrades.Contains("upgrade_cutter_carbide"),
                    CanAfford = wallet.CanAfford(450.00m)
                },
                new ShopUpgradeCardViewModel
                {
                    UpgradeId = "upgrade_cutter_diamond",
                    Title = "Lens Cutter T3 (Mandrino al Diamante)",
                    Description = "Consente lavorazione montature in acetato e lenti fotocromatiche ad alta velocità.",
                    Cost = 680.00m,
                    RequiredLevel = 3,
                    IsUnlocked = rep.CurrentLevel >= 3,
                    IsPurchased = _purchasedUpgrades.Contains("upgrade_cutter_diamond"),
                    CanAfford = wallet.CanAfford(680.00m)
                },
                new ShopUpgradeCardViewModel
                {
                    UpgradeId = "upgrade_repair_bench_t2",
                    Title = "Banco Riparazioni Professionale T2",
                    Description = "Ingranditore luminoso integrato e kit viti di precisione. +20% tolleranza minigioco.",
                    Cost = 1000.00m,
                    RequiredLevel = 4,
                    IsUnlocked = rep.CurrentLevel >= 4,
                    IsPurchased = _purchasedUpgrades.Contains("upgrade_repair_bench_t2"),
                    CanAfford = wallet.CanAfford(1000.00m)
                }
            };

            _view.RenderUpgrades(list);
        }

        public void PurchaseUpgrade(string upgradeId, decimal cost)
        {
            var wallet = _walletRepository.GetWallet();

            if (_purchasedUpgrades.Contains(upgradeId))
            {
                _view.ShowFeedback("Questo potenziamento è già stato installato.", isError: true);
                return;
            }

            if (!wallet.CanAfford(cost))
            {
                _view.ShowFeedback($"Fondi insufficienti. Costo: ${cost:F2}, Cassa: ${wallet.Balance:F2}.", isError: true);
                return;
            }

            var debitRes = wallet.Debit(cost, TransactionType.MachineUpgrade, $"Upgrade acquisto: {upgradeId}");
            if (debitRes.IsFailure)
            {
                _view.ShowFeedback(debitRes.Error, isError: true);
                return;
            }

            _purchasedUpgrades.Add(upgradeId);
            _walletRepository.SaveWallet(wallet);

            RefreshView();
            _view.ShowFeedback("Potenziamento installato con successo nel laboratorio!", isError: false);
        }
    }
}
