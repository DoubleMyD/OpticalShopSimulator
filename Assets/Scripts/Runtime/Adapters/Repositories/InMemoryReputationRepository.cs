using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryReputationRepository : IReputationRepository
    {
        private ReputationEngine _engine;

        public InMemoryReputationRepository(ReputationEngine initial = null)
        {
            _engine = initial ?? new ReputationEngine(0);
        }

        public ReputationEngine GetReputationEngine() => _engine;

        public void SaveReputationEngine(ReputationEngine reputationEngine)
        {
            _engine = reputationEngine;
        }
    }
}
