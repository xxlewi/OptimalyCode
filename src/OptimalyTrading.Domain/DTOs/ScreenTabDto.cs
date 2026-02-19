#nullable enable

namespace OptimalyTrading.Domain.DTOs;

public record ScreenTabDto(
    int Id,
    string Name,
    int ActiveHitCount
);
