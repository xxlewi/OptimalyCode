using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Interfaces;

public interface IBankrollService
{
    event Action? OnBankrollChanged;

    BankrollDto GetBankroll();
    BankrollSettingsDto GetSettings();
    DailyStateDto GetDailyState();

    void SwitchMode(StrategyMode mode);
    void SaveSettings(BankrollSettingsDto settings);
    void TopUp(decimal solAmount, decimal usdcAmount);
    void Withdraw(decimal usdAmount);
    void TogglePause();
    void ResetDay();
}
