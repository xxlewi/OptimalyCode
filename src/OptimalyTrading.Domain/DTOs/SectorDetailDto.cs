#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.DTOs;

public record SectorDetailDto
{
    public string SectorName { get; init; } = "";
    public string Etf { get; init; } = "";
    public decimal Change1D { get; init; }
    public decimal Change1W { get; init; }
    public decimal Change1M { get; init; }
    public decimal Change3M { get; init; }

    public TrendStrength TrendStrength => Change1D switch
    {
        >= 1.5m => TrendStrength.VeryStrong,
        >= 0.8m => TrendStrength.Strong,
        >= 0.3m => TrendStrength.Moderate,
        >= -0.3m => TrendStrength.Flat,
        >= -0.8m => TrendStrength.Weak,
        _ => TrendStrength.VeryWeak
    };

    public int TrendDirection => Change1D switch
    {
        > 0.3m => 1,
        < -0.3m => -1,
        _ => 0
    };
}
