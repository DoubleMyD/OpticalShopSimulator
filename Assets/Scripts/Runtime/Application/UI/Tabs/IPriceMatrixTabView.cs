using System.Collections.Generic;

namespace OpticalShop.Application.UI.Tabs
{
    public interface IPriceMatrixTabView
    {
        void Render(IReadOnlyList<PriceMatrixItemViewModel> items);
        void UpdateItemRow(PriceMatrixItemViewModel item);
        void ShowFeedback(string message, bool isError = false);
    }
}
