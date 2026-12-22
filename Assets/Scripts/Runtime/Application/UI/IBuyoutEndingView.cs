namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Passive View contract for the Commercial Buyout Victory &amp; Free Play ending overlay (GDD §20.13, UI-005).
    /// </summary>
    public interface IBuyoutEndingView
    {
        void Render(BuyoutEndingViewModel viewModel);
    }
}
