using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface ISmartWalletRepository
{
    /// <summary>Vrátí všechny aktivní smart wallets jako map address → entity (pro O(1) lookup).</summary>
    Task<IReadOnlyDictionary<string, SmartWalletEntity>> GetActiveMapAsync(CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task AddAsync(SmartWalletEntity entity, CancellationToken ct = default);

    /// <summary>Update LastSeenAtUtc — wallet se znovu objevil v trades.</summary>
    Task UpdateLastSeenAsync(string address, DateTime seenAtUtc, CancellationToken ct = default);
}
