using Main;
using OptimalyTrading.DataLayer.Extensions;
using OptimalyTrading.ServiceLayer.Extensions;
using OptimalyTrading.UtilitiesLayer.MappingProfiles;
using OptimalyTrading.Web.ViewModels;
var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5083");

builder.Services.AddDotVVM<DotvvmStartup>();
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddAutoMapper(typeof(AppMappingProfile).Assembly);
builder.Services.AddMockServices();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddTransient<TradingMasterPageViewModel>();
builder.Services.AddTransient<DashboardViewModel>();
builder.Services.AddTransient<LoginViewModel>();
builder.Services.AddTransient<MarketOverviewViewModel>();
builder.Services.AddTransient<InstrumentDetailViewModel>();
builder.Services.AddTransient<MyScreensViewModel>();
builder.Services.AddTransient<ScreenConfigViewModel>();
builder.Services.AddTransient<HistoryViewModel>();

var app = builder.Build();

// Static files z Web projektu (obrázky, fonty)
var webWwwroot = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "src", "OptimalyTrading.Web", "wwwroot"));
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(webWwwroot)
});
app.UseRouting();
app.UseSession();
app.UseDotVVM<DotvvmStartup>();

app.Run();
