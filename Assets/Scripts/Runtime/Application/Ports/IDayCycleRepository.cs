using OpticalShop.Domain.DayCycle;

namespace OpticalShop.Application.Ports
{
    public interface IDayCycleRepository
    {
        DayCycle GetDayCycle();
        void SaveDayCycle(DayCycle dayCycle);
    }
}

