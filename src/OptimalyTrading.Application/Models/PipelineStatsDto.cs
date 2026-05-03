using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed record PipelineStatsDto
{
    public int TotalDetectedToday { get; init; }
    public int FirehoseLast60s { get; init; }
    public int InAnalysisNow { get; init; }
    public int AnalysisCapacity { get; init; } = 50;
    public int RejectedTotal { get; init; }
    public int PassedTotal { get; init; }
    public int BoughtToday { get; init; }
    public int ActivePositions { get; init; }
    public decimal TodayPnLUsd { get; init; }
    public int ProfitableTrades { get; init; }
    public int LossTrades { get; init; }
    public Dictionary<RejectReason, int> RejectionBreakdown { get; init; } = new();
}
