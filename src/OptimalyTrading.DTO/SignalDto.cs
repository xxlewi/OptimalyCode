#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.DTO;

public record SignalDto
{
    public int Id { get; init; }
    public string Ticker { get; init; } = "";
    public SignalDirection Direction { get; init; }
    public int Confidence { get; init; }
    public decimal EntryPrice { get; init; }
    public decimal StopLoss { get; init; }
    public decimal TakeProfit { get; init; }
    public decimal RiskRewardRatio { get; init; }
    public DateTime GeneratedAt { get; init; }
    public string GeneratedAtFormattedText { get; init; } = "";
    public string[] Modules { get; init; } = Array.Empty<string>();
}
