using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface ISignalService
{
    Task<List<Signal>> GetSignalsAsync(int? instrumentId = null, CancellationToken ct = default);

    Task<Signal?> GetSignalAsync(int instrumentId, CancellationToken ct = default);

    Task<List<Signal>> GetHistoryAsync(int instrumentId, int count = 50, CancellationToken ct = default);

    Task<SignalStats> GetStatsAsync(CancellationToken ct = default);

    Task<SignalStatistics> GetStatisticsAsync(CancellationToken ct = default);

    Task<PerformanceData> GetPerformanceDataAsync(CancellationToken ct = default);

    Task<(List<SignalHistoryRecord> Signals, int TotalCount)> GetHistoryAsync(
        string? screenName = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        string? direction = null,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string? sortColumn = null,
        string? sortDirection = null,
        CancellationToken ct = default);
}

public record SignalStats(int TotalSignals, int ActiveSignals, decimal WinRate);

public record SignalHistoryRecord
{
    public DateTime Date { get; init; } = DateTime.MinValue;
    public string ScreenName { get; init; } = string.Empty;
    public string Ticker { get; init; } = string.Empty;
    public string Direction { get; init; } = string.Empty;
    public int Confidence { get; init; }
    public decimal EntryPrice { get; init; }
    public decimal? CurrentPrice { get; init; }
    public decimal? ReturnPercent { get; init; }
    public string Status { get; init; } = string.Empty;
}

public record SignalStatistics
{
    public int TotalSignals { get; init; }
    public int SignalsThisMonth { get; init; }
    public double HitRate { get; init; }
    public double HitRateChange { get; init; }
    public double AvgReturn { get; init; }
    public double AvgReturnChange { get; init; }
    public double SharpeRatio { get; init; }
    public string SharpeRatioTrend { get; init; } = string.Empty;
}

public record PerformanceData
{
    public List<string> Months { get; init; } = new();
    public List<decimal> TotalReturns { get; init; } = new();
    public Dictionary<string, List<decimal>> ScreenReturns { get; init; } = new();
}
