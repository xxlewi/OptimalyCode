#nullable enable

namespace OptimalyTrading.Domain.DTOs;

public record ScreenHistoryDto(
    DateTime Date,
    string Ticker,
    decimal EntryPrice,
    decimal? CurrentPrice,
    decimal? ReturnPercent,
    string Status,
    int HoldingMonths
);
