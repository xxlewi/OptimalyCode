using System;

namespace OptimalyTrading.DTO;

public record SignalHistoryDto(
    DateTime Date,
    string ScreenName,
    string Ticker,
    string Direction,
    int Confidence,
    decimal EntryPrice,
    decimal? CurrentPrice,
    decimal? ReturnPercent,
    string Status
);