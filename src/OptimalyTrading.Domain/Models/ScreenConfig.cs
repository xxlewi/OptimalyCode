using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Models;

public class ScreenConfig
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ScreenType ScreenType { get; set; }

    public string Parameters { get; set; } = string.Empty;

    public string? WatchlistJson { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
