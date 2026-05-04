namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Úzké rozhraní pro Solana RPC dotazy které V3HoldersService potřebuje.
/// Adapter pattern — produkční implementace wrappuje Solnet IRpcClient s retry logikou.
/// </summary>
public interface ISolanaHoldersQuery
{
    /// <summary>
    /// Vrátí top N holders pro daný mint (token accounts) s amounts nebo null pokud RPC selhal.
    /// Public RPC vrací typically max 20 entries.
    /// </summary>
    Task<IReadOnlyList<TokenHolder>?> GetLargestHoldersAsync(string mint, CancellationToken ct = default);

    /// <summary>
    /// Vrátí celkový supply tokenu (raw u64 amount) nebo null pokud RPC selhal.
    /// </summary>
    Task<TokenSupplyInfo?> GetSupplyAsync(string mint, CancellationToken ct = default);

    /// <summary>
    /// Batch lookup ownerů pro N token accounts (přes getMultipleAccounts).
    /// Vrací mapu tokenAccountAddress → ownerAddress. Token accounts co nejsou v mapě
    /// = unknown owner (RPC failed nebo neznámý layout).
    /// </summary>
    Task<IReadOnlyDictionary<string, string>?> GetTokenAccountOwnersAsync(IReadOnlyList<string> tokenAccountAddresses, CancellationToken ct = default);
}

/// <summary>Reprezentace token holder accountu (ne owner wallet — token account).</summary>
public sealed record TokenHolder(string TokenAccountAddress, string OwnerAddress, decimal UiAmount);

/// <summary>Token supply info — raw amount + decimals.</summary>
public sealed record TokenSupplyInfo(decimal UiAmount, int Decimals);
