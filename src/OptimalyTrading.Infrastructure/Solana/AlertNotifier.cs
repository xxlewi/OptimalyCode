using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Composite notifier — pošle alert na Discord webhook + Telegram bot souběžně.
/// Selhání jednoho kanálu nezablokuje druhý. Když je vše disabled, je to no-op.
///
/// Discord: webhook URL z portálu (Server Settings → Integrations → Webhooks).
/// Telegram: bot token z @BotFather, chat ID z https://api.telegram.org/bot{TOKEN}/getUpdates.
/// </summary>
public sealed class AlertNotifier : IAlertNotifier
{
    private readonly HttpClient _http;
    private readonly AlertOptions _options;
    private readonly ILogger<AlertNotifier> _logger;

    public AlertNotifier(HttpClient http, IOptions<AlertOptions> options, ILogger<AlertNotifier> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public bool IsEnabled =>
        (_options.Discord.Enabled && !string.IsNullOrWhiteSpace(_options.Discord.WebhookUrl)) ||
        (_options.Telegram.Enabled && !string.IsNullOrWhiteSpace(_options.Telegram.BotToken)
                                   && !string.IsNullOrWhiteSpace(_options.Telegram.ChatId));

    public async Task NotifyDecisionAsync(DecisionLogEntity decision, CancellationToken ct = default)
    {
        if (!IsEnabled) return;
        if (decision.FinalScore < _options.MinScoreForAlert) return;

        var tasks = new List<Task>();
        if (_options.Discord.Enabled && !string.IsNullOrWhiteSpace(_options.Discord.WebhookUrl))
            tasks.Add(SendDiscordSafeAsync(decision, ct));
        if (_options.Telegram.Enabled && !string.IsNullOrWhiteSpace(_options.Telegram.BotToken))
            tasks.Add(SendTelegramSafeAsync(decision, ct));

        if (tasks.Count > 0)
            await Task.WhenAll(tasks);
    }

    private async Task SendDiscordSafeAsync(DecisionLogEntity d, CancellationToken ct)
    {
        try
        {
            var action = (DecisionAction)d.Action;
            var color = action == DecisionAction.StrongBuy ? 0x00ff88
                      : action == DecisionAction.Buy ? 0x4dabf7
                      : 0xeab308; // Watch

            var payload = new
            {
                username = "OptimalyTrading",
                embeds = new[]
                {
                    new
                    {
                        title = $"{ActionEmoji(action)} {action} — ${d.Symbol}",
                        url = $"https://dexscreener.com/solana/{d.Mint}",
                        color,
                        description = $"**Final score:** {d.FinalScore}/150 ({d.Subtotal} subtotal × {d.NarrativeMultiplier:0.0})",
                        fields = new object[]
                        {
                            new { name = "V2 Dev", value = d.V2Score.ToString(), inline = true },
                            new { name = "V3 Holders", value = d.V3Score.ToString(), inline = true },
                            new { name = "V4 Velocity", value = d.V4Score.ToString(), inline = true },
                            new { name = "V5 Smart", value = d.V5Score.ToString(), inline = true },
                            new { name = "V6 Social", value = d.V6Score.ToString(), inline = true },
                            new { name = "Narrative", value = ((Narrative)d.Narrative).ToString(), inline = true },
                            new { name = "Mint", value = $"`{d.Mint}`", inline = false },
                            new { name = "Dev wallet", value = $"`{d.DevWallet}`", inline = false }
                        },
                        timestamp = d.DecidedAtUtc.ToString("o")
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var res = await _http.PostAsync(_options.Discord.WebhookUrl, content, ct);
            res.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Discord alert failed for mint {Mint}", d.Mint);
        }
    }

    private async Task SendTelegramSafeAsync(DecisionLogEntity d, CancellationToken ct)
    {
        try
        {
            var action = (DecisionAction)d.Action;
            var text = $"""
                {ActionEmoji(action)} *{action}* — `${d.Symbol}`
                Score: *{d.FinalScore}/150* ({d.Subtotal} × {d.NarrativeMultiplier:0.0})
                V2={d.V2Score} V3={d.V3Score} V4={d.V4Score} V5={d.V5Score} V6={d.V6Score}
                Narrative: {(Narrative)d.Narrative}
                Mint: `{d.Mint}`
                [DexScreener](https://dexscreener.com/solana/{d.Mint}) | [GMGN](https://gmgn.ai/sol/token/{d.Mint})
                """;

            var url = $"https://api.telegram.org/bot{_options.Telegram.BotToken}/sendMessage";
            var payload = new
            {
                chat_id = _options.Telegram.ChatId,
                text,
                parse_mode = "Markdown",
                disable_web_page_preview = true
            };

            var json = JsonSerializer.Serialize(payload);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var res = await _http.PostAsync(url, content, ct);
            res.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Telegram alert failed for mint {Mint}", d.Mint);
        }
    }

    private static string ActionEmoji(DecisionAction a) => a switch
    {
        DecisionAction.StrongBuy => "🟢🟢",
        DecisionAction.Buy => "🟢",
        DecisionAction.Watch => "🟡",
        _ => "⚪"
    };
}
