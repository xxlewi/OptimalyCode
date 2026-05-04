namespace OptimalyTrading.Infrastructure.Solana;

public sealed class SolanaOptions
{
    public const string SectionName = "Solana";

    /// <summary>
    /// Default RPC URL pro V1 + V2 (getAccountInfo, getSignaturesForAddress, getBalance).
    /// Public mainnet (null) tolerates tyto metody dobře — žádný placený tier potřeba.
    /// </summary>
    public string? RpcUrl { get; set; }

    /// <summary>
    /// V3 holders RPC override (getTokenLargestAccounts + getMultipleAccounts).
    /// Public mainnet blokuje getTokenLargestAccounts (HTTP 429), nutno přejít na Helius/QuickNode.
    /// Helius free tier (signup, no card): https://mainnet.helius-rpc.com/?api-key=YOUR_KEY
    /// Pokud null, použije se RpcUrl (i pokud je default public mainnet → V3 fail).
    /// </summary>
    public string? V3RpcUrl { get; set; }

    /// <summary>
    /// V2 score threshold pro enqueue do V3 holders queue.
    /// Default 5 = jen "promising" tokens (V2 score ≥ 5) jdou do V3.
    /// Šetří V3 RPC calls (drahé na public/free tier) — neutrácíme za rizikové dev wallety.
    /// </summary>
    public int V3MinV2Score { get; set; } = 5;

    /// <summary>
    /// V3 sampling rate (0.0-1.0). Default 1.0 = každý token co prošel V3MinV2Score → V3.
    /// Pro free tier (Helius 1M req/měsíc): 0.1 = 10% sample = ~50k V3 calls/měsíc dev usage.
    /// Pro produkci nastavit 1.0 nebo zvyšit Helius tier.
    /// </summary>
    public double V3SamplingRate { get; set; } = 1.0;

    /// <summary>true = zapnout V1 Bezpečnost worker (default true). False = užitečné pro local dev bez RPC.</summary>
    public bool V1Enabled { get; set; } = true;

    /// <summary>true = zapnout V2 Dev Wallet worker (default true).</summary>
    public bool V2Enabled { get; set; } = true;

    /// <summary>true = zapnout V3 Holders worker (default true).</summary>
    public bool V3Enabled { get; set; } = true;

    /// <summary>true = použít Redis pro DevWalletCache (perzistentní mezi restarty).</summary>
    public bool UseRedisCache { get; set; }

    /// <summary>Redis connection string (pokud UseRedisCache=true). Default: localhost:6379.</summary>
    public string? RedisConnectionString { get; set; }

    /// <summary>V1 worker settle delay — počká před prvním RPC voláním aby Solana RPC mělo čas na propagaci po Pump.fun create eventu.</summary>
    public int V1SettleDelaySeconds { get; set; } = 8;

    /// <summary>V3 worker settle delay — holders queries po V1 PASS. Default 5s.</summary>
    public int V3SettleDelaySeconds { get; set; } = 5;

    /// <summary>V2 thresholdy pro score calculator — tunitelné bez recompile.</summary>
    public V2ScoreThresholds V2Thresholds { get; set; } = new();

    /// <summary>V3 thresholdy pro holders score — tunitelné bez recompile.</summary>
    public V3ScoreThresholds V3Thresholds { get; set; } = new();
}

/// <summary>V3 holders score thresholdy — tunitelné přes appsettings → Solana:V3Thresholds:*.</summary>
public sealed class V3ScoreThresholds
{
    public decimal Top10ConcentrationExtremePct { get; set; } = 70m;
    public decimal Top10ConcentrationHighPct { get; set; } = 50m;
    public decimal Top10ConcentrationMediumPct { get; set; } = 30m;
    public decimal Top10ConcentrationGoodPct { get; set; } = 20m;

    public decimal DevHoldingHighPct { get; set; } = 20m;
    public decimal DevHoldingMediumPct { get; set; } = 10m;
    public decimal DevHoldingGoodPct { get; set; } = 1m;

    public decimal BondingCurveStuckPct { get; set; } = 80m;
    public decimal BondingCurveMigratingPct { get; set; } = 5m;

    public decimal SingleWhalePct { get; set; } = 30m;

    /// <summary>
    /// Pokud BC drží > tohoto %, je token ve "fresh phase" — top10 koncentrace + single whale
    /// jsou natural state (sniper boti dělají buys, nejsou ještě organic holders).
    /// Při fresh phase top10/whale penalty se NEAPLIKUJE (false positive prevention).
    /// </summary>
    public decimal FreshPhaseBcThresholdPct { get; set; } = 50m;
}

/// <summary>
/// V2 dev wallet score thresholdy. Defaults vychazi z empirickeho pozorovani Pump.fun ekosystemu 2026.
/// Lze tunit přes appsettings → Solana:V2Thresholds:* (calibration backtest).
/// </summary>
public sealed class V2ScoreThresholds
{
    /// <summary>Lifetime tx count pro SerialCreatorExtreme penalty (-5).</summary>
    public int SerialExtremeTokens { get; set; } = 50;

    /// <summary>Lifetime tx count pro SerialCreatorHigh penalty (-3).</summary>
    public int SerialHighTokens { get; set; } = 20;

    /// <summary>Lifetime tx count pro mild penalty (-1).</summary>
    public int SerialMildTokens { get; set; } = 10;

    /// <summary>24h burst pro BurstCreatorExtreme penalty (-3).</summary>
    public int BurstExtremeTokens { get; set; } = 5;

    /// <summary>24h burst pro BurstCreatorMild penalty (-1).</summary>
    public int BurstMildTokens { get; set; } = 2;

    /// <summary>Wallet age dní pro BrandNew penalty (-3).</summary>
    public int BrandNewMaxDays { get; set; } = 1;

    /// <summary>Wallet age dní pro Young penalty (-1).</summary>
    public int YoungMaxDays { get; set; } = 7;

    /// <summary>Wallet age dní pro experienced bonus (+1).</summary>
    public int ExperiencedMinDays { get; set; } = 60;

    /// <summary>SOL balance pro high-balance bonus (+1).</summary>
    public decimal HighSolBalance { get; set; } = 5m;

    /// <summary>SOL balance pro DrainedWallet penalty (-1).</summary>
    public decimal DrainedSolBalance { get; set; } = 0.1m;
}
