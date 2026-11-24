using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Adapters.Repositories
{
    public class InMemoryDayCycleRepository : IDayCycleRepository
    {
        private DayCycle _dayCycle;

        public InMemoryDayCycleRepository(DayCycle initial = null)
        {
            _dayCycle = initial ?? new DayCycle();
        }

        public DayCycle GetDayCycle() => _dayCycle;

        public void SaveDayCycle(DayCycle dayCycle)
        {
            _dayCycle = dayCycle;
        }
    }
}
