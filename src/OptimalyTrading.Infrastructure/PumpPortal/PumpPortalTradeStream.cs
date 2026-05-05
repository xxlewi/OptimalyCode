using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using Websocket.Client;

namespace OptimalyTrading.Infrastructure.PumpPortal;

/// <summary>
/// Druhý WebSocket subscriber pro per-token trade stream.
/// Singleton, drží 1 connection. Dynamicky add/remove mints přes incremental
/// subscribe/unsubscribe payloads.
///
/// Kontrast k PumpPortalClient:
///  - PumpPortalClient = subscribeNewToken (firehose new mints, stále PumpPortal — free)
///  - PumpPortalTradeStream = subscribeTokenTrade (per-mint trades)
///
/// Endpoint = PumpDev.io (NE PumpPortal).
/// PumpPortal od 1.5.2026 vyžaduje paid API key (0.02 SOL funded) pro subscribeTokenTrade.
/// PumpDev.io je free alternativa, identický payload format (drop-in replacement).
/// Docs: https://pumpdev.io/
/// </summary>
public sealed class PumpPortalTradeStream : BackgroundService, ITokenTradeStream
{
    private const string Endpoint = "wss://pumpdev.io/ws";

    private readonly ILogger<PumpPortalTradeStream> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ConcurrentDictionary<string, byte> _subscribedMints = new();
    private readonly List<ChannelWriter<TokenTradeEntity>> _subscribers = new();
    private readonly Lock _subscribersLock = new();
    private WebsocketClient? _client;
    private string _state = "Disconnected";
    private int _totalReceived;
    private int _totalPersisted;

    public string ConnectionState => _state;
    public int TotalTradesReceived => _totalReceived;
    public int TotalTradesPersisted => _totalPersisted;

    public PumpPortalTradeStream(
        ILogger<PumpPortalTradeStream> logger,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    public Task SubscribeMintsAsync(IReadOnlyList<string> mints, CancellationToken ct = default)
    {
        if (_client == null || mints.Count == 0) return Task.CompletedTask;

        var newMints = mints.Where(m => !string.IsNullOrEmpty(m) && _subscribedMints.TryAdd(m, 0)).ToList();
        if (newMints.Count == 0) return Task.CompletedTask;

        var payload = JsonSerializer.Serialize(new
        {
            method = "subscribeTokenTrade",
            keys = newMints
        });
        _client.Send(payload);
        _logger.LogInformation("PumpPortalTradeStream subscribed {Count} mints (total tracked={Tracked})", newMints.Count, _subscribedMints.Count);
        return Task.CompletedTask;
    }

    public Task UnsubscribeMintsAsync(IReadOnlyList<string> mints, CancellationToken ct = default)
    {
        if (_client == null || mints.Count == 0) return Task.CompletedTask;

        var removedMints = mints.Where(m => _subscribedMints.TryRemove(m, out _)).ToList();
        if (removedMints.Count == 0) return Task.CompletedTask;

        var payload = JsonSerializer.Serialize(new
        {
            method = "unsubscribeTokenTrade",
            keys = removedMints
        });
        _client.Send(payload);
        _logger.LogInformation("PumpPortalTradeStream unsubscribed {Count} mints (total tracked={Tracked})", removedMints.Count, _subscribedMints.Count);
        return Task.CompletedTask;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TokenTradeStream starting, connecting to {Endpoint} (PumpDev.io free)", Endpoint);

        var url = new Uri(Endpoint);
        _client = new WebsocketClient(url)
        {
            // 5 min keep-alive — tokeny s nízkým volume (např. fresh post-bonding) můžou
            // mít delší period bez trades. Default 60s causal reconnect cascade.
            ReconnectTimeout = TimeSpan.FromMinutes(5),
            ErrorReconnectTimeout = TimeSpan.FromSeconds(10)
        };

        _client.ReconnectionHappened.Subscribe(info =>
        {
            _logger.LogInformation("PumpPortalTradeStream reconnected: {Type}", info.Type);
            _state = $"Connected ({info.Type})";

            // Po reconnectu re-subscribe všechny tracked mints (server nepamatuje session).
            var tracked = _subscribedMints.Keys.ToList();
            if (tracked.Count > 0)
            {
                var payload = JsonSerializer.Serialize(new
                {
                    method = "subscribeTokenTrade",
                    keys = tracked
                });
                _client.Send(payload);
                _logger.LogInformation("PumpPortalTradeStream re-subscribed {Count} mints after reconnect", tracked.Count);
            }
        });

        _client.DisconnectionHappened.Subscribe(info =>
        {
            _logger.LogWarning("PumpPortalTradeStream disconnected: {Type}", info.Type);
            _state = $"Disconnected ({info.Type})";
        });

        _client.MessageReceived.Subscribe(msg =>
        {
            if (msg.MessageType == System.Net.WebSockets.WebSocketMessageType.Text && msg.Text != null)
            {
                // Debug: log první 3 trade messages (s txType) abychom viděli formát.
                if (_totalPersisted < 3 && msg.Text.Contains("\"txType\""))
                {
                    _logger.LogInformation("TradeStream first trade msg: {Msg}", msg.Text.Length > 400 ? msg.Text[..400] : msg.Text);
                }
                _ = HandleMessageAsync(msg.Text, stoppingToken);
            }
        });

        await _client.Start();

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Normální shutdown signál — pokračujeme cleanup nize.
        }

        _logger.LogInformation("PumpPortalTradeStream stopping");
        await _client.Stop(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, "shutdown");
    }

    public IAsyncEnumerable<TokenTradeEntity> SubscribeAsync(CancellationToken ct = default)
    {
        // Per-subscriber bounded channel (1024 / DropOldest) — pomalý konzument neblokuje WS thread.
        var ch = Channel.CreateBounded<TokenTradeEntity>(
            new BoundedChannelOptions(1024)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true
            });

        lock (_subscribersLock)
        {
            _subscribers.Add(ch.Writer);
        }

        ct.Register(() =>
        {
            lock (_subscribersLock)
            {
                _subscribers.Remove(ch.Writer);
            }
            ch.Writer.TryComplete();
        });

        return ch.Reader.ReadAllAsync(ct);
    }

    private void Broadcast(TokenTradeEntity entity)
    {
        ChannelWriter<TokenTradeEntity>[] snapshot;
        lock (_subscribersLock)
        {
            if (_subscribers.Count == 0) return;
            snapshot = _subscribers.ToArray();
        }

        foreach (var writer in snapshot)
        {
            writer.TryWrite(entity);
        }
    }

    private async Task HandleMessageAsync(string json, CancellationToken ct)
    {
        Interlocked.Increment(ref _totalReceived);

        if (!TryParseTrade(json, out var entity))
        {
            return; // Subscribe confirmation messages atd.
        }

        // Phase 8.2+: fan-out k strategy subscriberům PŘED persist (čerstvost > durability).
        Broadcast(entity);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<ITokenTradeRepository>();
            await repo.AddAsync(entity, ct);
            Interlocked.Increment(ref _totalPersisted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist trade for mint {Mint}", entity.Mint);
        }
    }

    /// <summary>
    /// Parse PumpPortal subscribeTokenTrade message:
    /// {"signature":"...","mint":"...","traderPublicKey":"...","txType":"buy|sell",
    ///  "tokenAmount":...,"solAmount":...,"newTokenBalance":...,"vSolInBondingCurve":...,
    ///  "vTokensInBondingCurve":...,"marketCapSol":...,"pool":"pump"}
    /// </summary>
    private static bool TryParseTrade(string json, out TokenTradeEntity entity)
    {
        entity = new TokenTradeEntity();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("txType", out var txTypeProp)) return false;
            var txType = txTypeProp.GetString();
            if (txType != "buy" && txType != "sell") return false;

            entity.ReceivedAtUtc = DateTime.UtcNow;
            entity.TxType = txType;
            entity.Signature = GetString(root, "signature");
            entity.Mint = GetString(root, "mint");
            entity.TraderPublicKey = GetString(root, "traderPublicKey");
            entity.TokenAmount = GetDecimal(root, "tokenAmount");
            entity.SolAmount = GetDecimal(root, "solAmount");
            entity.NewTokenBalance = GetDecimal(root, "newTokenBalance");
            entity.VSolInBondingCurve = GetDecimal(root, "vSolInBondingCurve");
            entity.VTokensInBondingCurve = GetDecimal(root, "vTokensInBondingCurve");
            entity.MarketCapSol = GetDecimal(root, "marketCapSol");
            entity.Pool = GetString(root, "pool");
            entity.RawJson = json;

            return !string.IsNullOrEmpty(entity.Mint) && !string.IsNullOrEmpty(entity.Signature);
        }
        catch
        {
            // Malformed JSON nebo chybějící pole — TryParse pattern, vracíme false (subscribe ack messages atd.).
            return false;
        }
    }

    private static string GetString(JsonElement root, string property) =>
        root.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

    private static decimal GetDecimal(JsonElement root, string property) =>
        root.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

    public override void Dispose()
    {
        _client?.Dispose();
        base.Dispose();
    }
}
