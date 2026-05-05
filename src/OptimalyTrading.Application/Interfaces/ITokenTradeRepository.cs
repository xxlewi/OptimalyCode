using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface ITokenTradeRepository
{
    /// <summary>Insert raw trade. ON CONFLICT DO NOTHING (idempotent dle Signature).</summary>
    Task AddAsync(TokenTradeEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountByMintSinceAsync(string mint, DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>Aggregace tradů pro daný mint v time window — vrací metriky pro score calc.</summary>
    Task<TradeWindowMetrics> GetWindowMetricsAsync(string mint, DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>Distinct buyers v daném time window (pro V4 identity breakdown lookup).</summary>
    Task<IReadOnlyList<string>> GetDistinctBuyersAsync(string mint, DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>Nejnovější MC v range [fromUtc, untilUtc]. 0 = žádný trade v okně (token mrtvý / nekomunikuje).
    /// Používá V4BacktestWorker pro validaci outcome v širokém okně 30-90 min od checkpointu.</summary>
    Task<decimal> GetLatestMcInRangeAsync(string mint, DateTime fromUtc, DateTime untilUtc, CancellationToken ct = default);

    /// <summary>Nejnovější známé MC pro mint bez časového omezení (jen MC > 0).
    /// V4VelocityService fallback když 5m okno je prázdné — zachycuje neaktivní ale ne mrtvé tokeny.</summary>
    Task<decimal> GetLastKnownMcAsync(string mint, CancellationToken ct = default);
}
