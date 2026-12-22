namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Passive View contract for the non-blocking Progressive Onboarding Tip HUD toast (GDD §20.12, UI-006).
    /// </summary>
    public interface IOnboardingTipsView
    {
        void Render(OnboardingTipToastViewModel viewModel);
    }
}
