namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Úzké rozhraní pro Solana RPC dotazy které V1SecurityCheckService potřebuje.
/// Adapter pattern — produkční implementace wrappuje Solnet IRpcClient.
/// </summary>
public interface ISolanaTokenQuery
{
    /// <summary>Vrátí raw account info pro daný account (mint nebo bonding curve PDA) nebo null pokud RPC selhal.</summary>
    Task<SolanaAccountInfo?> GetAccountInfoAsync(string address, CancellationToken ct = default);
}

/// <summary>
/// Kompaktní reprezentace Solana account info — base64 data + owner program.
/// </summary>
public sealed record SolanaAccountInfo(string DataBase64, string OwnerProgramId);
