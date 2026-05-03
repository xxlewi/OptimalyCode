using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Mock;

public sealed class MockBankrollService : IBankrollService
{
    private BankrollDto _bankroll;
    private BankrollSettingsDto _settings;
    private DailyStateDto _daily;
    private readonly object _lock = new();

    public event Action? OnBankrollChanged;

    public MockBankrollService(IPipelineDataService pipelineService)
    {
        _settings = BankrollSettingsDto.Preset(StrategyMode.Balanced);
        _bankroll = new BankrollDto
        {
            SolBalance = 1.5m,
            UsdcBalance = 75m,
            SolPriceUsd = 150m,
            InPositionsUsd = 0m,
            TodayPnLUsd = 0m,
            ReserveUsd = 30m,
            StartingBankrollUsd = 300m
        };
        _daily = new DailyStateDto
        {
            TradesToday = 0,
            CurrentSlStreak = 0,
            ActivePositionCount = 0,
            TodayPnLUsd = 0,
            TodayMaxLossUsd = 30m,
            IsPaused = false
        };

        // Subscribe to pipeline updates to refresh bankroll snapshot
        pipelineService.OnPipelineUpdated += () => RefreshFromPipeline(pipelineService);
    }

    public BankrollDto GetBankroll() { lock (_lock) return _bankroll; }
    public BankrollSettingsDto GetSettings() { lock (_lock) return _settings; }
    public DailyStateDto GetDailyState() { lock (_lock) return _daily; }

    public void SwitchMode(StrategyMode mode)
    {
        lock (_lock)
        {
            _settings = BankrollSettingsDto.Preset(mode);
        }
        OnBankrollChanged?.Invoke();
    }

    public void SaveSettings(BankrollSettingsDto settings)
    {
        lock (_lock)
        {
            _settings = settings with { Mode = StrategyMode.Custom };
        }
        OnBankrollChanged?.Invoke();
    }

    public void TopUp(decimal solAmount, decimal usdcAmount)
    {
        lock (_lock)
        {
            _bankroll = _bankroll with
            {
                SolBalance = _bankroll.SolBalance + solAmount,
                UsdcBalance = _bankroll.UsdcBalance + usdcAmount
            };
        }
        OnBankrollChanged?.Invoke();
    }

    public void Withdraw(decimal usdAmount)
    {
        lock (_lock)
        {
            // Withdraw z USDC primárně, pak ze SOL
            var fromUsdc = Math.Min(usdAmount, _bankroll.UsdcBalance);
            var remaining = usdAmount - fromUsdc;
            var fromSol = remaining / _bankroll.SolPriceUsd;
            _bankroll = _bankroll with
            {
                UsdcBalance = _bankroll.UsdcBalance - fromUsdc,
                SolBalance = Math.Max(0, _bankroll.SolBalance - fromSol)
            };
        }
        OnBankrollChanged?.Invoke();
    }

    public void TogglePause()
    {
        lock (_lock)
        {
            _daily = _daily with { IsPaused = !_daily.IsPaused };
        }
        OnBankrollChanged?.Invoke();
    }

    public void ResetDay()
    {
        lock (_lock)
        {
            _daily = _daily with
            {
                TradesToday = 0,
                CurrentSlStreak = 0,
                TodayPnLUsd = 0,
                IsPaused = false
            };
        }
        OnBankrollChanged?.Invoke();
    }

    private void RefreshFromPipeline(IPipelineDataService pipeline)
    {
        var active = pipeline.GetActivePositions();
        var stats = pipeline.GetStats();

        lock (_lock)
        {
            var inPositions = active.Sum(p => p.InvestedUsd);
            var todayPnL = stats.TodayPnLUsd;
            var maxLoss = (decimal)(_settings.DailyLossLimitPct / 100.0) * _bankroll.StartingBankrollUsd;

            _bankroll = _bankroll with
            {
                InPositionsUsd = inPositions,
                TodayPnLUsd = todayPnL,
                ReserveUsd = (decimal)(_settings.ReservePct / 100.0) * _bankroll.StartingBankrollUsd
            };

            _daily = _daily with
            {
                ActivePositionCount = active.Count,
                TodayPnLUsd = todayPnL,
                TodayMaxLossUsd = maxLoss,
                TradesToday = stats.BoughtToday
            };
        }
    }
}
