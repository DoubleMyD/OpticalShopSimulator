namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Passive View contract for the dedicated Pause Menu overlay (UI-002).
    /// </summary>
    public interface IPauseMenuView
    {
        void Render(PauseMenuViewModel viewModel);
    }
}