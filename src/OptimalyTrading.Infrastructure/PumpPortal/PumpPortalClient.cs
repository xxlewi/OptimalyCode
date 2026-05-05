using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using Websocket.Client;

namespace OptimalyTrading.Infrastructure.PumpPortal;

/// <summary>WebSocket klient pro PumpPortal — stream nových tokenů z Pump.fun.</summary>
public sealed class PumpPortalClient : BackgroundService, IPumpPortalClient
{
    private const string Endpoint = "wss://pumpportal.fun/api/data";
    private const string SubscribePayload = "{\"method\":\"subscribeNewToken\"}";
    private const int MaxRecentMessages = 200;

    private const int MaxSeenSignatures = 10_000;

    private readonly ILogger<PumpPortalClient> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IV1SecurityCheckQueue _v1Queue;
    private readonly ConcurrentDictionary<string, byte> _seenSignatures = new();
    private readonly ConcurrentQueue<string> _seenSigOrder = new();
    private readonly ConcurrentQueue<RawMessageDto> _recent = new();
    private readonly List<ChannelWriter<PumpPortalCreateEventEntity>> _createSubscribers = new();
    private readonly Lock _createSubscribersLock = new();
    private WebsocketClient? _client;
    private string _state = "Disconnected";
    private int _totalReceived;
    private int _totalPersisted;

    public event Action<RawMessageDto>? OnMessage;
    public event Action<string>? OnConnectionStateChanged;

    public string ConnectionState => _state;
    public DateTimeOffset? ConnectedSinceUtc { get; private set; }
    public int TotalMessagesReceived => _totalReceived;
    public int TotalMessagesPersisted => _totalPersisted;
    public DateTimeOffset? LastMessageAtUtc { get; private set; }

    public PumpPortalClient(
        ILogger<PumpPortalClient> logger,
        IServiceScopeFactory scopeFactory,
        IV1SecurityCheckQueue v1Queue)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
        _v1Queue = v1Queue;
    }

    public IReadOnlyList<RawMessageDto> GetRecentMessages(int max = 100) =>
        _recent.Reverse().Take(max).ToList();

    public IAsyncEnumerable<PumpPortalCreateEventEntity> SubscribeCreateEventsAsync(CancellationToken ct = default)
    {
        // 256 stačí — create events jsou max ~5/s v peak (vs 1000+/s trades).
        var ch = Channel.CreateBounded<PumpPortalCreateEventEntity>(
            new BoundedChannelOptions(256)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = true,
                SingleWriter = true
            });

        lock (_createSubscribersLock) _createSubscribers.Add(ch.Writer);
        ct.Register(() =>
        {
            lock (_createSubscribersLock) _createSubscribers.Remove(ch.Writer);
            ch.Writer.TryComplete();
        });

        return ch.Reader.ReadAllAsync(ct);
    }

    private void BroadcastCreateEvent(PumpPortalCreateEventEntity entity)
    {
        ChannelWriter<PumpPortalCreateEventEntity>[] snapshot;
        lock (_createSubscribersLock)
        {
            if (_createSubscribers.Count == 0) return;
            snapshot = _createSubscribers.ToArray();
        }
        foreach (var w in snapshot) w.TryWrite(entity);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PumpPortalClient starting, connecting to {Endpoint}", Endpoint);

        var url = new Uri(Endpoint);
        _client = new WebsocketClient(url)
        {
            ReconnectTimeout = TimeSpan.FromSeconds(60),
            ErrorReconnectTimeout = TimeSpan.FromSeconds(10)
        };

        _client.ReconnectionHappened.Subscribe(info =>
        {
            _logger.LogInformation("PumpPortal reconnected: {Type}", info.Type);
            UpdateState($"Connected ({info.Type})");
            ConnectedSinceUtc = DateTimeOffset.UtcNow;
            _client.Send(SubscribePayload);
        });

        _client.DisconnectionHappened.Subscribe(info =>
        {
            _logger.LogWarning("PumpPortal disconnected: {Type}, {Description}", info.Type, info.CloseStatusDescription);
            UpdateState($"Disconnected ({info.Type})");
            ConnectedSinceUtc = null;
        });

        _client.MessageReceived.Subscribe(msg =>
        {
            if (msg.MessageType == System.Net.WebSockets.WebSocketMessageType.Text && msg.Text != null)
            {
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
            // expected on shutdown
        }

        _logger.LogInformation("PumpPortalClient stopping");
        await _client.Stop(System.Net.WebSockets.WebSocketCloseStatus.NormalClosure, "shutdown");
    }

    private async Task HandleMessageAsync(string json, CancellationToken ct)
    {
        Interlocked.Increment(ref _totalReceived);
        LastMessageAtUtc = DateTimeOffset.UtcNow;

        var dto = new RawMessageDto
        {
            ReceivedAtUtc = LastMessageAtUtc.Value,
            Json = json,
            Source = "PumpPortal"
        };

        _recent.Enqueue(dto);
        while (_recent.Count > MaxRecentMessages && _recent.TryDequeue(out _)) { }

        OnMessage?.Invoke(dto);

        await TryPersistAsync(json, dto.ReceivedAtUtc, ct);
    }

    private async Task TryPersistAsync(string json, DateTimeOffset receivedAtUtc, CancellationToken ct)
    {
        if (!TryParseCreate(json, out var entity))
        {
            return;
        }

        // LRU dedup: signature jsme uz videli v session → skip (po reconnectu by jinak zkusil insert).
        if (!_seenSignatures.TryAdd(entity.Signature, 0)) return;
        _seenSigOrder.Enqueue(entity.Signature);
        while (_seenSignatures.Count > MaxSeenSignatures && _seenSigOrder.TryDequeue(out var oldSig))
        {
            _seenSignatures.TryRemove(oldSig, out _);
        }

        entity.ReceivedAtUtc = receivedAtUtc.UtcDateTime;
        entity.RawJson = json;

        // Phase 8.3+: fan-out PŘED persist (čerstvost > durability) — Reputation Gate
        // potřebuje signál okamžitě, DB write trvá 5-50ms.
        BroadcastCreateEvent(entity);

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IPumpPortalEventRepository>();
            await repo.AddAsync(entity, ct);
            Interlocked.Increment(ref _totalPersisted);

            // Phase 1: enqueue V1 bezpecnostni check (s dev walletem pro pripadny V2 chain)
            _v1Queue.Enqueue(new V1CheckRequest(entity.Mint, entity.BondingCurveKey, entity.TraderPublicKey));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist PumpPortal create event for mint {Mint}", entity.Mint);
        }
    }

    private static bool TryParseCreate(string json, out PumpPortalCreateEventEntity entity)
    {
        entity = new PumpPortalCreateEventEntity();
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("txType", out var txTypeProp) || txTypeProp.GetString() != "create")
            {
                return false;
            }

            entity.TxType = "create";
            entity.Signature = GetString(root, "signature");
            entity.Mint = GetString(root, "mint");
            entity.TraderPublicKey = GetString(root, "traderPublicKey");
            entity.InitialBuy = GetDecimal(root, "initialBuy");
            entity.SolAmount = GetDecimal(root, "solAmount");
            entity.BondingCurveKey = GetString(root, "bondingCurveKey");
            entity.VTokensInBondingCurve = GetDecimal(root, "vTokensInBondingCurve");
            entity.VSolInBondingCurve = GetDecimal(root, "vSolInBondingCurve");
            entity.MarketCapSol = GetDecimal(root, "marketCapSol");
            entity.Name = GetString(root, "name");
            entity.Symbol = GetString(root, "symbol");
            entity.Uri = GetString(root, "uri");
            entity.IsMayhemMode = root.TryGetProperty("is_mayhem_mode", out var mayhem) && mayhem.GetBoolean();
            entity.Pool = GetString(root, "pool");

            return !string.IsNullOrEmpty(entity.Mint) && !string.IsNullOrEmpty(entity.Signature);
        }
        catch
        {
            return false;
        }
    }

    private static string GetString(JsonElement root, string property)
    {
        if (root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? "";
        }
        return "";
    }

    private static decimal GetDecimal(JsonElement root, string property)
    {
        if (root.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.Number)
        {
            return value.GetDecimal();
        }
        return 0m;
    }

    private void UpdateState(string newState)
    {
        _state = newState;
        OnConnectionStateChanged?.Invoke(newState);
    }

    public override void Dispose()
    {
        _client?.Dispose();
        base.Dispose();
    }
}
