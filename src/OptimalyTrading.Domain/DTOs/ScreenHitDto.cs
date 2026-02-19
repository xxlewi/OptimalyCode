#nullable enable

namespace OptimalyTrading.Domain.DTOs;

public record ScreenHitDto(
    int Id,
    string Ticker,
    string Name,
    decimal DropPercent,
    bool IsNew,
    DateTime DetectedAt,
    Dictionary<string, bool> TechnicalCriteria,
    Dictionary<string, string> FundamentalData,
    int MatchScore,
    int MaxScore
);
