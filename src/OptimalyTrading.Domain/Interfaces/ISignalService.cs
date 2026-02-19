using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface ISignalService
{
    Task<List<Signal>> GetSignalsAsync(int? instrumentId = null, CancellationToken ct = default);

    Task<Signal?> GetSignalAsync(int instrumentId, CancellationToken ct = default);

    Task<List<Signal>> GetHistoryAsync(int instrumentId, int count = 50, CancellationToken ct = default);

    Task<SignalStats> GetStatsAsync(CancellationToken ct = default);
}

public record SignalStats(int TotalSignals, int ActiveSignals, decimal WinRate);
