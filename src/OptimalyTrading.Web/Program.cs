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

// /health — vraci 200 pokud PumpPortal pripojeny < 60s, DB dostupna a queues nezahlcene; jinak 503.
app.MapGet("/health", async (
    IPumpPortalClient pump,
    IV1SecurityCheckQueue v1Queue,
    IV2DevWalletQueue v2Queue,
    IV3HoldersQueue v3Queue,
    TradingDbContext db,
    CancellationToken ct) =>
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

    // Queue alert: pokud overflow > 0 nebo pending > 80% kapacity = workers zaostavaji.
    var v1Pending = v1Queue.PendingCount;
    var v1Healthy = v1Queue.OverflowCount == 0 && v1Pending < 800;
    checks["v1_queue"] = new { pending = v1Pending, overflow = v1Queue.OverflowCount, healthy = v1Healthy };

    var v2Pending = v2Queue.PendingCount;
    var v2Healthy = v2Queue.OverflowCount == 0 && v2Pending < 1600;
    checks["v2_queue"] = new { pending = v2Pending, overflow = v2Queue.OverflowCount, healthy = v2Healthy };

    var v3Pending = v3Queue.PendingCount;
    var v3Healthy = v3Queue.OverflowCount == 0 && v3Pending < 1600;
    checks["v3_queue"] = new { pending = v3Pending, overflow = v3Queue.OverflowCount, healthy = v3Healthy };

    var ok = pumpHealthy && dbHealthy && v1Healthy && v2Healthy && v3Healthy;
    return Results.Json(new { ok, checks }, statusCode: ok ? 200 : 503);
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
