using Main;
using OptimalyTrading.DataLayer.Extensions;
using OptimalyTrading.ServiceLayer.Extensions;
using OptimalyTrading.UtilitiesLayer.MappingProfiles;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5083");

builder.Services.AddDotVVM<DotvvmStartup>();
builder.Services.AddDataLayer(builder.Configuration);
builder.Services.AddAutoMapper(typeof(AppMappingProfile));
builder.Services.AddMockServices();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseDotVVM<DotvvmStartup>();

app.Run();
