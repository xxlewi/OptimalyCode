using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Placeholder implementace IBankrollService pro detection-only fázi (žádné trading nemáme).
/// Vrací prázdný stav (0 SOL, 0 pozic, no PnL) — UI Rozpocet.razor zobrazí jako "trading
/// vrstva ještě není napojena". Setters jsou no-op (uživatel může klikat, nic se nestane).
///
/// Až bude implementovaná execution layer, nahradit reálnou službou napojenou na peněženku.
/// </summary>
public sealed class StubBankrollService : IBankrollService
{
    public event Action? OnBankrollChanged
    {
        add { /* no-op — žádné změny v stub režimu. */ }
        remove { }
    }

    public BankrollDto GetBankroll() => new();

    public BankrollSettingsDto GetSettings() => BankrollSettingsDto.Preset(StrategyMode.Balanced);

    public DailyStateDto GetDailyState() => new();

    public void SwitchMode(StrategyMode mode) { }

    public void SaveSettings(BankrollSettingsDto settings) { }

    public void TopUp(decimal solAmount, decimal usdcAmount) { }

    public void Withdraw(decimal usdAmount) { }

    public void TogglePause() { }

    public void ResetDay() { }
}
