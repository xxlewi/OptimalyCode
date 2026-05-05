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

        // Cluster
        [AdaptiveSettingKeys.ClusterSuperHubDegree] = new(Min: 20m, Max: 500m, MaxChangePerHourPct: 30m),
    };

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
