#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.DTOs;

public record ScreenDetailDto(
    int Id,
    string Name,
    ScreenType Type,
    string Description
);
