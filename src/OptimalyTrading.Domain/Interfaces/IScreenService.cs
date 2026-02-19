using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IScreenService
{
    Task<List<ScreenConfig>> GetConfigsAsync(CancellationToken ct = default);

    Task SaveConfigAsync(ScreenConfig config, CancellationToken ct = default);

    Task<List<ScreenResult>> RunScreenAsync(int screenConfigId, CancellationToken ct = default);

    Task<List<ScreenTabDto>> GetUserScreensAsync(CancellationToken ct = default);

    Task<ScreenDetailDto> GetScreenDetailAsync(int screenId, CancellationToken ct = default);

    Task<List<ScreenHitDto>> GetActiveHitsAsync(int screenId, CancellationToken ct = default);

    Task<ScreenStatsDto> GetStatsAsync(int screenId, CancellationToken ct = default);

    Task<List<ScreenHistoryDto>> GetHistoryAsync(int screenId, CancellationToken ct = default);

    Task IgnoreHitAsync(int hitId, CancellationToken ct = default);
}
