#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.DTOs;

public record CurrencyStrengthDto
{
    public string CurrencyCode { get; init; } = "";
    public decimal StrengthScore { get; init; }
    public decimal ChangePercent { get; init; }

    public CurrencyStrengthLevel StrengthLevel => StrengthScore switch
    {
        >= 80 => CurrencyStrengthLevel.VeryStrong,
        >= 60 => CurrencyStrengthLevel.Strong,
        >= 40 => CurrencyStrengthLevel.Neutral,
        >= 20 => CurrencyStrengthLevel.Weak,
        _ => CurrencyStrengthLevel.VeryWeak
    };
}
