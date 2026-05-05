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

    // === Helius multi-endpoint config (Phase 8.0) ===

    /// <summary>Standard Helius mainnet RPC s API key — používá se pro WebSocket subscriptions
    /// (Phase 8.2 SmartMoneyWatcher). WS nepodporuje secure/gatekeeper endpointy.</summary>
    public string? HeliusMainnetRpcUrl { get; set; }

    /// <summary>Secure (geo-distributed dedikovaný) endpoint pro běžné RPC queries (V1/V2/V3/V5).
    /// Žádný downside oproti mainnet, jen rychlejší. Ve výchozím použít pro non-WS calls.</summary>
    public string? HeliusSecureRpcUrl { get; set; }

    /// <summary>Gatekeeper RPC endpoint (beta) — MEV protection + post-trade rebates.
    /// Použít POUZE pro real BUY/SELL (Phase 8.5). Zbytečné pro queries (vyšší cost).</summary>
    public string? HeliusGatekeeperRpcUrl { get; set; }

    /// <summary>Enhanced Solana API base URL — parsed transactions/history (Phase 8.2 funder tracker).
    /// Šetří 2× quotu vs raw RPC parsování.</summary>
    public string? HeliusEnhancedApiUrl { get; set; }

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

    /// <summary>true = zapnout V4 Velocity worker + trade stream (default true).</summary>
    public bool V4Enabled { get; set; } = true;

    /// <summary>true = zapnout V5 Smart Money worker (default true).</summary>
    public bool V5Enabled { get; set; } = true;

    /// <summary>true = zapnout ExecutionWorker (DryRun BUY/SELL simulation). Default true.</summary>
    public bool ExecutionEnabled { get; set; } = true;

    /// <summary>true = ExecutionWorker auto-buy nové StrongBuy decisions (DryRun). Default true v dev. Pro real trading vyžaduje config Execution:Mode=Real.</summary>
    public bool ExecutionAutoBuyEnabled { get; set; } = true;

    /// <summary>true = AdaptiveCalibrator auto-apply VŠECH suggestions na AdaptiveSettings (po projití bounds).
    /// false (default) = jen suggest-only nebo conditional auto-apply podle <see cref="AdaptiveAutoApplySafeMinSampleSize"/>.</summary>
    public bool AdaptiveAutoApplyEnabled { get; set; } = false;

    /// <summary>Conditional auto-apply (jen když <see cref="AdaptiveAutoApplyEnabled"/>=false):
    /// pokud sample size regime snapshotu ≥ tento threshold AND bounds OK → auto-apply.
    /// 0 (default) = vypnuto, vše čeká na manuální schválení.
    /// Doporučená hodnota pro production: 100 (statisticky robustní vzorek).</summary>
    public int AdaptiveAutoApplySafeMinSampleSize { get; set; } = 0;

    /// <summary>V3 score threshold pro enqueue do V5 smart money queue (default 5).</summary>
    public int V5MinV3Score { get; set; } = 5;

    /// <summary>V3 score threshold pro enqueue V4 velocity tracking (default 7 = high quality).</summary>
    public int V4MinV3Score { get; set; } = 7;

    /// <summary>Maximum sledovaných mintů v LRU pool (default 50).</summary>
    public int V4MaxTrackedMints { get; set; } = 50;

    /// <summary>V4 worker interval check sec (default 30).</summary>
    public int V4WorkerIntervalSeconds { get; set; } = 30;

    /// <summary>Po kolika minutách auto-unsubscribe sledovaný mint (default 60).</summary>
    public int V4TrackingWindowMinutes { get; set; } = 60;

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

    /// <summary>V4 thresholdy pro velocity score — tunitelné bez recompile.</summary>
    public V4ScoreThresholds V4Thresholds { get; set; } = new();
}

/// <summary>V4 velocity score thresholdy — tunitelné přes appsettings → Solana:V4Thresholds:*.</summary>
public sealed class V4ScoreThresholds
{
    /// <summary>Buy/sell SOL ratio pro ExtremeBuyingPressure (+3).</summary>
    public decimal RatioExtreme { get; set; } = 5m;
    /// <summary>Buy/sell ratio pro StrongBuying (+2).</summary>
    public decimal RatioStrong { get; set; } = 2m;
    /// <summary>Buy/sell ratio pro MildBuying (+1).</summary>
    public decimal RatioMild { get; set; } = 1.2m;
    /// <summary>Buy/sell ratio pro SellingPressure (-2).</summary>
    public decimal RatioSelling { get; set; } = 0.5m;

    /// <summary>Trades/min pro VeryActive (+2).</summary>
    public decimal TradesPerMinVeryActive { get; set; } = 20m;
    /// <summary>Trades/min pro Active (+1).</summary>
    public decimal TradesPerMinActive { get; set; } = 10m;
    /// <summary>Trades/min pro Dying (-2).</summary>
    public decimal TradesPerMinDying { get; set; } = 1m;

    /// <summary>Buyer acceleration (1m × 5 / 5m unique) pro AcceleratingMomentum (+2).</summary>
    public decimal AccelerationStrong { get; set; } = 1.5m;
    /// <summary>Buyer acceleration pro GrowingMomentum (+1).</summary>
    public decimal AccelerationGrowing { get; set; } = 1.0m;
    /// <summary>Buyer acceleration pro Decelerating (-2).</summary>
    public decimal AccelerationDecelerating { get; set; } = 0.5m;

    /// <summary>SOL inflow trend pro AcceleratingInflow (+2).</summary>
    public decimal InflowTrendStrong { get; set; } = 2m;
    /// <summary>SOL inflow trend pro DecreasingInflow (-2).</summary>
    public decimal InflowTrendWeak { get; set; } = 0.5m;

    // === Vlna 1 hardening: volume + significance ===

    /// <summary>
    /// Min total buy SOL v 5m okně pro relevantní data. Pod threshold = MicroVolume flag,
    /// buy bonus se neaplikuje (mikrotrades 0.01 SOL nejsou skutečný momentum).
    /// </summary>
    public decimal MicroVolumeBuySolMax { get; set; } = 0.5m;

    /// <summary>
    /// Total buy SOL pro HighVolume bonus +1. Indikuje institucionální/whale aktivitu.
    /// </summary>
    public decimal HighVolumeBuySolMin { get; set; } = 5m;

    /// <summary>
    /// Min trade count v 5m pro statistically significant accel/inflow ratio.
    /// Pod threshold se acceleration ignoruje (1-2 trades = noise, ne signal).
    /// </summary>
    public int MinTradesForSignificance { get; set; } = 5;

    /// <summary>
    /// Min úspěšných V4 checků (s daty) v posledních N minutách pro ConsistentActivity bonus.
    /// </summary>
    public int ConsistencyMinChecks { get; set; } = 3;

    /// <summary>
    /// Časové okno (minuty) pro konzistenci — kolik předchozích checků se kontroluje.
    /// </summary>
    public int ConsistencyWindowMinutes { get; set; } = 10;

    // === Vlna 2 hardening: Market Cap aware ===

    /// <summary>
    /// Min market cap (SOL) pro OptimalMarketCap zónu (sweet spot pro upside).
    /// Pod = fresh BC, nedostatek organic activity, vyšší rug risk.
    /// </summary>
    public decimal OptimalMarketCapMinSol { get; set; } = 30m;

    /// <summary>
    /// Max market cap (SOL) pro OptimalMarketCap zónu.
    /// Nad = post-viral, limited 5x-10x upside, momentum už je mainstream.
    /// </summary>
    public decimal OptimalMarketCapMaxSol { get; set; } = 1000m;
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
