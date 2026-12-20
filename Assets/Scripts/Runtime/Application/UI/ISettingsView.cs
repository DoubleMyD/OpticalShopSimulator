namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Passive View contract for the shared Settings Panel (UI-002).
    /// </summary>
    public interface ISettingsView
    {
        void Render(SettingsViewModel viewModel);
    }
}