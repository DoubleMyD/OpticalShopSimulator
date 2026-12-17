using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Economy;
using Blocks.Gameplay.Stations;
using NUnit.Framework;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Events;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Adapters.Tests
{
    public class AdapterAssemblySmokeTests
    {
        [Test]
        public void Given_AdaptersAssembly_When_TypesReferenced_Then_ResolvesCompileTimeTypes()
        {
            var compositionRootType = typeof(GameCompositionRoot);
            var jsonSerializerType = typeof(JsonSerializerAdapter);
            var storageAdapterType = typeof(LocalLowSaveStorageAdapter);
            var inventoryServiceType = typeof(InventoryService);
            var eventBusType = typeof(UnityDomainEventBus);
            var itemCatalogType = typeof(SItemCatalog);
            var stationQueryType = typeof(StationQueryService);
            var customerManagerType = typeof(CustomerManager);
            var walletType = typeof(Wallet);
            var openShopUseCaseType = typeof(OpenShopUseCase);

            Assert.IsNotNull(compositionRootType);
            Assert.IsNotNull(jsonSerializerType);
            Assert.IsNotNull(storageAdapterType);
            Assert.IsNotNull(inventoryServiceType);
            Assert.IsNotNull(eventBusType);
            Assert.IsNotNull(itemCatalogType);
            Assert.IsNotNull(stationQueryType);
            Assert.IsNotNull(customerManagerType);
            Assert.IsNotNull(walletType);
            Assert.IsNotNull(openShopUseCaseType);

            Assert.AreEqual("OpticalShop.Adapters", compositionRootType.Assembly.GetName().Name);
            Assert.AreSame(compositionRootType.Assembly, itemCatalogType.Assembly);
            Assert.AreSame(compositionRootType.Assembly, stationQueryType.Assembly);
            Assert.AreSame(compositionRootType.Assembly, customerManagerType.Assembly);
            Assert.AreEqual("OpticalShop.Domain", walletType.Assembly.GetName().Name);
            Assert.AreEqual("OpticalShop.Application", openShopUseCaseType.Assembly.GetName().Name);

            var serializer = new JsonSerializerAdapter();
            Assert.IsNotNull(serializer);
        }

        [Test]
        public void Given_InMemoryWalletRepository_When_DefaultInitialized_Then_BalanceIs250AndDebtIsZero()
        {
            var repo = new InMemoryWalletRepository();
            var wallet = repo.GetWallet();

            Assert.IsNotNull(wallet);
            Assert.AreEqual(250.00m, wallet.Balance);
            Assert.AreEqual(0.00m, wallet.OutstandingCreditDebt);
        }
    }
}
