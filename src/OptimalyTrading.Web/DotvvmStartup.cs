using DotVVM.Framework.Configuration;
using DotVVM.Framework.ResourceManagement;
using DotVVM.Framework.Routing;
using DotVVM.Framework.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

namespace OptimalyTrading.Web;

public class DotvvmStartup : IDotvvmStartup
{
    public void ConfigureServices(IServiceCollection services)
    {
        // DI registrace pro ViewModels je již v Program.cs, zde se nic nepřidává.
    }

    public void Configure(DotvvmConfiguration config, string applicationPath)
    {
        config.RouteTable.Add("Dashboard", "Dashboard", "Views/Dashboard.dothtml");
        config.RouteTable.Add("MarketOverview", "MarketOverview", "Views/MarketOverview.dothtml");
        config.RouteTable.Add("InstrumentDetail", "InstrumentDetail/{Ticker}", "Views/InstrumentDetail.dothtml");
        config.RouteTable.Add("MyScreens", "MyScreens", "Views/MyScreens.dothtml");
        config.RouteTable.Add("ScreenConfig", "ScreenConfig/{Id?}", "Views/ScreenConfig.dothtml");
        config.RouteTable.Add("History", "History", "Views/History.dothtml");
        config.RouteTable.Add("Login", "Login", "Views/Login.dothtml");
        config.RouteTable.Add("Default", "{*path}", "Views/MasterPages/AuthLayout.dotmaster");
    }
}