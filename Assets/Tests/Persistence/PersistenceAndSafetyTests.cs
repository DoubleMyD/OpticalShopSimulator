using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Tests.Persistence
{
    public class MockStoragePort : ISaveStoragePort
    {
        private readonly Dictionary<string, string> _storage = new Dictionary<string, string>();

        public void SaveAtomic(string slotKey, string payload) => _storage[slotKey] = payload;
        public string Load(string slotKey) => _storage[slotKey];
        public bool Exists(string slotKey) => _storage.ContainsKey(slotKey);
        public void Delete(string slotKey) => _storage.Remove(slotKey);
        public IReadOnlyList<SaveSlotMetadata> GetAvailableSlots() => new List<SaveSlotMetadata>();
    }

    public class MockWorkbenchSafetyService : IWorkbenchSafetyService
    {
        public bool WasEjected { get; private set; }
        public WorkbenchSafetyResetResult EjectActiveSlotsToShelves()
        {
            WasEjected = true;
            return new WorkbenchSafetyResetResult(clearedLenses: 1, clearedFrames: 1);
        }
    }

    public class SimpleJsonSerializer : IJsonSerializerPort
    {
        public string Serialize<T>(T obj) => "{\"SchemaVersion\":1}";
        public T Deserialize<T>(string json) => Activator.CreateInstance<T>();
    }

    public static class PersistenceAndSafetyTests
    {
        public static void RunAll()
        {
            TestWorkbenchSafetyTriggeredOnSave();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception($"[Assertion Failed] {message}");
        }

        public static void TestWorkbenchSafetyTriggeredOnSave()
        {
            var safetyService = new MockWorkbenchSafetyService();
            var storage = new MockStoragePort();
            var serializer = new SimpleJsonSerializer();

            var dayCycleRepo = new TestDayCycleRepo(new DayCycleAggregate(1));
            var walletRepo = new TestWalletRepo(new Wallet(150m));
            var repRepo = new TestRepRepo(new ReputationEngine(0));
            var pricingRepo = new TestPricingRepo(new PricingMatrix());
            var rivalRepo = new TestRivalRepo(new RivalShop());

            var saveUseCase = new SaveGameUseCase(
                dayCycleRepo, walletRepo, repRepo, pricingRepo, rivalRepo,
                safetyService, storage, serializer, null
            );

            var res = saveUseCase.Execute("slot_01");
            Assert(res.IsSuccess, "SaveGameUseCase should succeed.");
            Assert(safetyService.WasEjected, "Workbench Safety Service must be invoked on save to clear active cutter slots.");
            Assert(storage.Exists("slot_01"), "Save slot must exist in storage.");
        }

        private class TestDayCycleRepo : IDayCycleRepository
        {
            private DayCycleAggregate _dc;
            public TestDayCycleRepo(DayCycleAggregate dc) => _dc = dc;
            public DayCycleAggregate GetDayCycle() => _dc;
            public void SaveDayCycle(DayCycleAggregate dayCycle) => _dc = dayCycle;
        }

        private class TestWalletRepo : IWalletRepository
        {
            private Wallet _w;
            public TestWalletRepo(Wallet w) => _w = w;
            public Wallet GetWallet() => _w;
            public void SaveWallet(Wallet wallet) => _w = wallet;
        }

        private class TestRepRepo : IReputationRepository
        {
            private ReputationEngine _re;
            public TestRepRepo(ReputationEngine re) => _re = re;
            public ReputationEngine GetReputationEngine() => _re;
            public void SaveReputationEngine(ReputationEngine engine) => _re = engine;
        }

        private class TestPricingRepo : IPricingRepository
        {
            private PricingMatrix _pm;
            public TestPricingRepo(PricingMatrix pm) => _pm = pm;
            public PricingMatrix GetPricingMatrix() => _pm;
            public void SavePricingMatrix(PricingMatrix pm) => _pm = pm;
        }

        private class TestRivalRepo : IRivalShopRepository
        {
            private RivalShop _rs;
            public TestRivalRepo(RivalShop rs) => _rs = rs;
            public RivalShop GetRivalShop() => _rs;
            public void SaveRivalShop(RivalShop rs) => _rs = rs;
        }
    }
}
