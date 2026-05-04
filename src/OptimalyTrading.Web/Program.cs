using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure;
using OptimalyTrading.Infrastructure.Persistence;
using OptimalyTrading.Web.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

// /health — vraci 200 pokud PumpPortal pripojeny < 60s a DB dostupna, jinak 503.
app.MapGet("/health", async (IPumpPortalClient pump, TradingDbContext db, CancellationToken ct) =>
{
    var checks = new Dictionary<string, object>();

    var pumpHealthy = pump.ConnectionState.StartsWith("Connected", StringComparison.Ordinal)
        && pump.LastMessageAtUtc.HasValue
        && (DateTimeOffset.UtcNow - pump.LastMessageAtUtc.Value) < TimeSpan.FromSeconds(60);
    checks["pumpportal"] = new
    {
        state = pump.ConnectionState,
        lastMessageAgeSec = pump.LastMessageAtUtc.HasValue
            ? (int)(DateTimeOffset.UtcNow - pump.LastMessageAtUtc.Value).TotalSeconds
            : (int?)null,
        healthy = pumpHealthy
    };

    bool dbHealthy;
    try
    {
        dbHealthy = await db.Database.CanConnectAsync(ct);
    }
    catch
    {
        dbHealthy = false;
    }
    checks["database"] = new { healthy = dbHealthy };

    var ok = pumpHealthy && dbHealthy;
    return Results.Json(new { ok, checks }, statusCode: ok ? 200 : 503);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
