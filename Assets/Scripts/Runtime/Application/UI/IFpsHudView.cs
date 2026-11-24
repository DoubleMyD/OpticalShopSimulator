namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Passive View contract for the First-Person HUD per GDD Section 14.1.
    /// Implemented by a Unity UI Toolkit MonoBehaviour in the presentation layer.
    /// </summary>
    public interface IFpsHudView
    {
        void Render(FpsHudViewModel viewModel);
        void SetInteractionPrompt(bool visible, string promptText);
        void SetGraceWarning(bool visible, float secondsRemaining);
        void ShowToastNotification(string message, string level = "info");
    }
}
