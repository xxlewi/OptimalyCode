namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Konfigurace Phase 7 alerts. Defaults: oba kanály disabled.
/// Sekce v appsettings.json: "Alerts": { "Discord": {...}, "Telegram": {...} }.
/// </summary>
public sealed class AlertOptions
{
    public const string SectionName = "Alerts";

    public DiscordAlertOptions Discord { get; set; } = new();
    public TelegramAlertOptions Telegram { get; set; } = new();

    /// <summary>Min FinalScore pro alert. Default 75 = Signal threshold.</summary>
    public int MinScoreForAlert { get; set; } = 75;
}

public sealed class DiscordAlertOptions
{
    public bool Enabled { get; set; } = false;
    public string? WebhookUrl { get; set; }
}

public sealed class TelegramAlertOptions
{
    public bool Enabled { get; set; } = false;
    public string? BotToken { get; set; }
    public string? ChatId { get; set; }
}
