using DotVVM.Framework.ViewModel;

namespace OptimalyTrading.Web.ViewModels;

public class TradingMasterPageViewModel : DotvvmViewModelBase
{
    public string CurrentUserName { get; set; } = "Demo User";

    public int UnreadAlertsCount { get; set; } = 3;

    public bool IsDarkMode { get; set; }

    public string TodayText { get; set; } = DateTime.Now.ToString("dd.MM.yyyy");
}
