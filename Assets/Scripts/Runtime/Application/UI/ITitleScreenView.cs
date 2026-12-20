namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Passive View contract for the Title Screen (UI-001).
    /// Implemented by a Unity UI Toolkit MonoBehaviour adapter in OpticalShop.Adapters.
    /// </summary>
    public interface ITitleScreenView
    {
        void Render(TitleScreenViewModel viewModel);
    }
}