using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Per-key bounds + change rate limit. Phase 4 safeguard layer.
/// AdaptiveCalibrator + manual override volá <see cref="Validate"/> před aplikací.
/// </summary>
public static class AdaptiveSettingBounds
{
    public sealed record Bounds(decimal Min, decimal Max, decimal MaxChangePerHourPct);

    /// <summary>Per-key safety bounds. Hodnota MIMO range = reject. Změna nad rate limit = reject.</summary>
    public static readonly IReadOnlyDictionary<string, Bounds> Map = new Dictionary<string, Bounds>
    {
        // V4 backtest — pump/dump thresholds (% delta)
        [AdaptiveSettingKeys.PumpThresholdPct] = new(Min: 5m, Max: 100m, MaxChangePerHourPct: 30m),
        [AdaptiveSettingKeys.DumpThresholdPct] = new(Min: -100m, Max: -5m, MaxChangePerHourPct: 30m),
        [AdaptiveSettingKeys.ValidationDelayMin] = new(Min: 30m, Max: 240m, MaxChangePerHourPct: 50m),
        [AdaptiveSettingKeys.WindowStartOffsetMin] = new(Min: 5m, Max: 120m, MaxChangePerHourPct: 50m),
        [AdaptiveSettingKeys.WindowEndOffsetMin] = new(Min: 30m, Max: 240m, MaxChangePerHourPct: 50m),

        // TP/SL ladder (multipliers)
        [AdaptiveSettingKeys.Tp1Multi] = new(Min: 1.1m, Max: 5m, MaxChangePerHourPct: 20m),
        [AdaptiveSettingKeys.Tp2Multi] = new(Min: 1.5m, Max: 10m, MaxChangePerHourPct: 20m),
        [AdaptiveSettingKeys.Tp3Multi] = new(Min: 2m, Max: 100m, MaxChangePerHourPct: 30m),
        [AdaptiveSettingKeys.SlMulti] = new(Min: 0.1m, Max: 0.9m, MaxChangePerHourPct: 15m),

        // Time-based exit
        [AdaptiveSettingKeys.MaxHoldHours] = new(Min: 1m, Max: 48m, MaxChangePerHourPct: 30m),
        [AdaptiveSettingKeys.TimeExitMinPeak] = new(Min: 1.05m, Max: 3m, MaxChangePerHourPct: 20m),

        // Decision pipeline
        [AdaptiveSettingKeys.MinFinalScoreForAutoBuy] = new(Min: 50m, Max: 150m, MaxChangePerHourPct: 15m),
        [AdaptiveSettingKeys.MinFinalScoreForBackfill] = new(Min: 40m, Max: 100m, MaxChangePerHourPct: 20m),
        [AdaptiveSettingKeys.DefaultBuySol] = new(Min: 0.001m, Max: 1m, MaxChangePerHourPct: 50m),

        // Trailing stop
        [AdaptiveSettingKeys.TrailActivationMulti] = new(Min: 1.2m, Max: 5m, MaxChangePerHourPct: 20m),
        [AdaptiveSettingKeys.TrailDrawdownMulti] = new(Min: 0.4m, Max: 0.9m, MaxChangePerHourPct: 15m),

        // Cluster
        [AdaptiveSettingKeys.ClusterSuperHubDegree] = new(Min: 20m, Max: 500m, MaxChangePerHourPct: 30m),
    };

    /// <summary>Cross-key dependency rules — TP1 &lt; TP2 &lt; TP3, SL &lt; 1 &lt; TP1, atd.
    /// Vrací (ok, reason). Volá AdaptiveCalibrator + ApproveSuggestion před aplikací.
    /// Aktuální hodnoty získává přes <paramref name="getCurrent"/> delegate.</summary>
    public static (bool Ok, string? Reason) ValidateDependencies(
        string key, decimal proposedValue, Func<string, decimal, decimal> getCurrent)
    {
        switch (key)
        {
            case AdaptiveSettingKeys.Tp1Multi:
            {
                var tp2 = getCurrent(AdaptiveSettingKeys.Tp2Multi, 2.5m);
                if (proposedValue >= tp2) return (false, $"TP1 must be < TP2 ({tp2})");
                if (proposedValue <= 1m) return (false, "TP1 must be > 1× (profit threshold)");
                return (true, null);
            }
            case AdaptiveSettingKeys.Tp2Multi:
            {
                var tp1 = getCurrent(AdaptiveSettingKeys.Tp1Multi, 1.5m);
                var tp3 = getCurrent(AdaptiveSettingKeys.Tp3Multi, 5m);
                if (proposedValue <= tp1) return (false, $"TP2 must be > TP1 ({tp1})");
                if (proposedValue >= tp3) return (false, $"TP2 must be < TP3 ({tp3})");
                return (true, null);
            }
            case AdaptiveSettingKeys.Tp3Multi:
            {
                var tp2 = getCurrent(AdaptiveSettingKeys.Tp2Multi, 2.5m);
                if (proposedValue <= tp2) return (false, $"TP3 must be > TP2 ({tp2})");
                return (true, null);
            }
            case AdaptiveSettingKeys.SlMulti:
            {
                if (proposedValue >= 1m) return (false, "SL must be < 1× (loss threshold)");
                return (true, null);
            }
            case AdaptiveSettingKeys.TrailActivationMulti:
            {
                var tp1 = getCurrent(AdaptiveSettingKeys.Tp1Multi, 1.5m);
                if (proposedValue < tp1) return (false, $"Trail activation should be ≥ TP1 ({tp1}) — jinak trail fíruje před TP1 partial");
                return (true, null);
            }
            case AdaptiveSettingKeys.MinFinalScoreForBackfill:
            {
                var autoBuy = getCurrent(AdaptiveSettingKeys.MinFinalScoreForAutoBuy, 75m);
                if (proposedValue >= autoBuy) return (false, $"Backfill threshold must be < AutoBuy ({autoBuy})");
                return (true, null);
            }
            default:
                return (true, null); // žádná dependency
        }
    }

    /// <summary>Validuje navrženou hodnotu. Vrací (ok, reason — null pokud ok).</summary>
    public static (bool Ok, string? Reason) Validate(string key, decimal newValue, decimal currentValue)
    {
        if (!Map.TryGetValue(key, out var bounds))
        {
            return (true, null); // unknown key = bez safeguard, allow
        }

        if (newValue < bounds.Min || newValue > bounds.Max)
        {
            return (false, $"out of bounds [{bounds.Min}, {bounds.Max}], proposed {newValue}");
        }

        if (currentValue > 0)
        {
            var changePct = Math.Abs((newValue - currentValue) / currentValue) * 100m;
            if (changePct > bounds.MaxChangePerHourPct)
            {
                return (false, $"change {changePct:0.0}% > rate limit {bounds.MaxChangePerHourPct}% per hour");
            }
        }

        return (true, null);
    }
}
