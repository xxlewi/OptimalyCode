#nullable enable

namespace OptimalyTrading.Domain.DTOs;

public record ScreenStatsDto(
    int TotalHits,
    decimal HitRate,
    int SuccessfulHits,
    decimal AvgReturn,
    decimal BestReturn,
    string BestTicker
);
