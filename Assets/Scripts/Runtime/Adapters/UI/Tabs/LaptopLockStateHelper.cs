using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI.Tabs
{
    /// <summary>
    /// Shared declarative class-toggling helpers for the OpticOS Laptop Hub tab adapters.
    /// Applies the 3 semantic lock classes and feedback states via USS classes only (zero inline styles).
    /// </summary>
    internal static class LaptopLockStateHelper
    {
        public const string LockedLimitedClass = "is-locked-limited";
        public const string LockedFundsClass = "is-locked-funds";
        public const string LockedProgressionClass = "is-locked-progression";
        public const string DoneClass = "is-done";
        public const string ActiveClass = "is-active";
        public const string SelectedClass = "is-selected";
        public const string DisabledClass = "is-disabled";
        public const string FeedbackSuccessClass = "laptop-feedback--success";
        public const string FeedbackErrorClass = "laptop-feedback--error";

        public static void SetVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList(UIConstants.HiddenClass, !visible);
        }

        public static void ClearLockClasses(VisualElement element)
        {
            if (element == null)
                return;

            element.RemoveFromClassList(LockedLimitedClass);
            element.RemoveFromClassList(LockedFundsClass);
            element.RemoveFromClassList(LockedProgressionClass);
            element.RemoveFromClassList(DisabledClass);
            element.RemoveFromClassList(DoneClass);
            element.RemoveFromClassList(ActiveClass);
        }

        /// <summary>Applies exactly one lock class (priority: Limited, Progression, Funds).</summary>
        public static void ApplyLockState(VisualElement element, bool isLimited, bool isProgressionLocked, bool isFundsLocked)
        {
            if (element == null)
                return;

            ClearLockClasses(element);
            if (isLimited) element.AddToClassList(LockedLimitedClass);
            else if (isProgressionLocked) element.AddToClassList(LockedProgressionClass);
            else if (isFundsLocked) element.AddToClassList(LockedFundsClass);
        }

        public static void ApplyFeedback(Label label, string message, bool isError)
        {
            if (label == null)
                return;

            label.text = message ?? string.Empty;
            label.EnableInClassList(UIConstants.HiddenClass, string.IsNullOrEmpty(message));
            label.EnableInClassList(FeedbackErrorClass, isError);
            label.EnableInClassList(FeedbackSuccessClass, !isError);
        }
    }
}
