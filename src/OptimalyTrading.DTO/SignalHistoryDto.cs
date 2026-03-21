using System;

namespace OptimalyTrading.DTO;

public record SignalHistoryDto(
    int Id,
    string Ticker,
    DateTime GeneratedAt,
    decimal EntryPrice,
    decimal? CurrentPrice,
    decimal ReturnPercent,
    string Status,
    int HoldingMonths
);