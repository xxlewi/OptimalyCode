namespace OptimalyTrading.Infrastructure.Solana;

public sealed class SolanaOptions
{
    public const string SectionName = "Solana";

    /// <summary>
    /// Custom RPC URL. Pokud null/empty, použije se public mainnet (api.mainnet-beta.solana.com).
    /// Pro produkci doporučeno: https://mainnet.helius-rpc.com/?api-key=...
    /// </summary>
    public string? RpcUrl { get; set; }
}
