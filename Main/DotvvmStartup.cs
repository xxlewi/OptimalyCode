using DotVVM.Framework.Configuration;
using DotVVM.Framework.ResourceManagement;
using DotVVM.Framework.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Main;

public class DotvvmStartup : IDotvvmStartup, IDotvvmServiceConfigurator
{
    public void ConfigureServices(IDotvvmServiceCollection services)
    {
    }

    public void Configure(DotvvmConfiguration config, string applicationPath)
    {
        ConfigureRoutes(config);
        ConfigureControls(config);
        ConfigureResources(config);
    }

    private void ConfigureRoutes(DotvvmConfiguration config)
    {
        config.RouteTable.Add("Default", "", "Views/Dashboard.dothtml");
        config.RouteTable.Add("Login", "login", "Views/Login.dothtml");
        config.RouteTable.Add("Logout", "logout", "Views/Login.dothtml");
        config.RouteTable.Add("Dashboard", "Dashboard", "Views/Dashboard.dothtml");
        config.RouteTable.Add("MarketOverview", "market-overview", "Views/MarketOverview.dothtml");
        config.RouteTable.Add("InstrumentDetail", "InstrumentDetail/{Ticker}", "Views/InstrumentDetail.dothtml");
        config.RouteTable.Add("MyScreens", "MyScreens", "Views/MyScreens.dothtml");
        config.RouteTable.Add("ScreenConfigNew", "ScreenConfig", "Views/ScreenConfig.dothtml");
        config.RouteTable.Add("ScreenConfigEdit", "ScreenConfig/{Id:int}", "Views/ScreenConfig.dothtml");
        config.RouteTable.Add("History", "History", "Views/History.dothtml");
    }

    private void ConfigureControls(DotvvmConfiguration config)
    {
        config.Markup.AddMarkupControl("ot", "SidebarNavigation", "Views/Controls/Layout/SidebarNavigation.dotcontrol");
        config.Markup.AddMarkupControl("ot", "Logo", "Views/Controls/Layout/Logo.dotcontrol");
        config.Markup.AddMarkupControl("ot", "UserMenu", "Views/Controls/Layout/UserMenu.dotcontrol");
        config.Markup.AddMarkupControl("ot", "PriceCard", "Views/Controls/Trading/PriceCard.dotcontrol");
        config.Markup.AddMarkupControl("ot", "SignalBadge", "Views/Controls/Trading/SignalBadge.dotcontrol");
        config.Markup.AddMarkupControl("ot", "RegimeBanner", "Views/Controls/Trading/RegimeBanner.dotcontrol");
        config.Markup.AddMarkupControl("ot", "SectorMap", "Views/Controls/Trading/SectorMap.dotcontrol");
        config.Markup.AddMarkupControl("ot", "ToastContainer", "Views/Controls/ToastContainer.dotcontrol");
    }

    private void ConfigureResources(DotvvmConfiguration config)
    {
        // Cesta k wwwroot souborům v Web projektu (N-tier: Main/ → src/OptimalyTrading.Web/wwwroot/)
        const string wwwroot = "../src/OptimalyTrading.Web/wwwroot";

        // Tabler UI framework
        config.Resources.Register("tabler-css", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/dist/css/tabler.min.css")
        });
        config.Resources.Register("tabler-icons", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/dist/tabler-icons.min.css"),
            Dependencies = new[] { "tabler-css" }
        });
        config.Resources.Register("tabler-js", new ScriptResource
        {
            Location = new FileResourceLocation($"{wwwroot}/dist/js/tabler.min.js"),
            Dependencies = new[] { "tabler-css" }
        });

        // OptimalyTrading custom CSS
        config.Resources.Register("ot-variables", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/css/ot-variables.css"),
            Dependencies = new[] { "tabler-css" }
        });
        config.Resources.Register("ot-components", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/css/ot-components.css"),
            Dependencies = new[] { "ot-variables" }
        });
        config.Resources.Register("ot-charts", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/css/ot-charts.css"),
            Dependencies = new[] { "ot-components" }
        });
        config.Resources.Register("ot-pages", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/css/ot-pages.css"),
            Dependencies = new[] { "ot-components" }
        });
        config.Resources.Register("ot-screens", new StylesheetResource
        {
            Location = new FileResourceLocation($"{wwwroot}/css/ot-screens.css"),
            Dependencies = new[] { "ot-components" }
        });

        // JS libraries
        config.Resources.Register("apexcharts", new ScriptResource
        {
            Location = new FileResourceLocation($"{wwwroot}/lib/apexcharts/apexcharts.min.js")
        });
        config.Resources.Register("lightweight-charts", new ScriptResource
        {
            Location = new FileResourceLocation($"{wwwroot}/lib/lightweight-charts/dist/lightweight-charts.standalone.production.js")
        });

        // Page modules
        config.Resources.Register("market-overview-module", new ScriptModuleResource(
            new FileResourceLocation($"{wwwroot}/js/pages/market-overview-module.js"))
        {
            Dependencies = new[] { "apexcharts", "lightweight-charts" }
        });
        config.Resources.Register("ot-instrument-detail-module", new ScriptModuleResource(
            new FileResourceLocation($"{wwwroot}/js/pages/instrument-detail-module.js"))
        {
            Dependencies = new[] { "lightweight-charts" }
        });
        config.Resources.Register("ot-screen-config-module", new ScriptModuleResource(
            new FileResourceLocation($"{wwwroot}/js/pages/screen-config-module.js")));
        config.Resources.Register("ot-history-module", new ScriptModuleResource(
            new FileResourceLocation($"{wwwroot}/js/pages/history-module.js"))
        {
            Dependencies = new[] { "apexcharts" }
        });
    }
}
