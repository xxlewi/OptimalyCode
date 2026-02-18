#nullable enable

namespace OptimalyTrading.Domain.DTOs;

public record EarningsEventDto
{
    public DateTime Date { get; init; }
    public string Ticker { get; init; } = "";
    public string CompanyName { get; init; } = "";
    public string Timing { get; init; } = "";
    public decimal? EstimatedEps { get; init; }
    public decimal? PreviousEps { get; init; }

    public bool IsToday => Date.Date == DateTime.Today;
    public bool IsTomorrow => Date.Date == DateTime.Today.AddDays(1);
}
