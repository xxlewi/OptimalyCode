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

builder.Services.AddTransient<TradingMasterPageViewModel>();
builder.Services.AddTransient<DashboardViewModel>();
builder.Services.AddTransient<LoginViewModel>();
builder.Services.AddTransient<MarketOverviewViewModel>();
builder.Services.AddTransient<InstrumentDetailViewModel>();
builder.Services.AddTransient<MyScreensViewModel>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseDotVVM<DotvvmStartup>();

app.Run();
