namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Úzké rozhraní pro Solana RPC dotazy které V2DevWalletService potřebuje.
/// Adapter pattern — produkční implementace wrappuje Solnet IRpcClient,
/// test může snadno mockovat bez 60+ metod.
/// </summary>
public interface ISolanaWalletQuery
{
    /// <summary>
    /// Vrátí signatures pro daný wallet (max <paramref name="limit"/>) nebo null pokud RPC selhal.
    /// Implementace má built-in retry s exponential backoff.
    /// </summary>
    Task<IReadOnlyList<WalletSignature>?> GetSignaturesAsync(string address, int limit, CancellationToken ct = default);

    /// <summary>
    /// Vrátí balance v lamports nebo null pokud RPC selhal.
    /// </summary>
    Task<ulong?> GetBalanceLamportsAsync(string address, CancellationToken ct = default);

    /// <summary>
    /// Najde funder = sender prvního incoming SOL transfer pro daný wallet.
    /// Algorithm: oldest signature → getTransaction → parse balance changes → identify sender.
    /// Vrací null pokud nelze určit (RPC fail, no incoming SOL, exotic tx).
    /// </summary>
    Task<WalletFunderInfo?> GetFunderAsync(string wallet, CancellationToken ct = default);
}

public sealed record WalletSignature(string Signature, long? BlockTime);

public sealed record WalletFunderInfo(
    string FunderAddress,
    decimal AmountSol,
    long? Slot,
    long? BlockTime,
    string Signature);
