using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Repository port managing persistent shop progression state (upgrades, seating expansions,
    /// tutorial flags, buyout completion, cutter heads, inventory snapshots, financial history, and furniture layout).
    /// </summary>
    public interface IShopProgressionRepository
    {
        ShopProgressionState GetProgression();
        void SaveProgression(ShopProgressionState state);
    }
}
