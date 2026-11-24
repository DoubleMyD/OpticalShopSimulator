namespace OpticalShop.Application.UI.Tabs
{
    public interface IRivalIntelTabView
    {
        void RenderIntel(RivalIntelViewModel intel);
        void ShowFeedback(string message, bool isError = false);
    }
}
