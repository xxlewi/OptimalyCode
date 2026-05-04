namespace OptimalyTrading.Infrastructure.Solana;

public sealed class SolanaOptions
{
    public const string SectionName = "Solana";

    /// <summary>
    /// Custom RPC URL. Pokud null/empty, použije se public mainnet (api.mainnet-beta.solana.com).
    /// Pro produkci doporučeno: https://mainnet.helius-rpc.com/?api-key=...
    /// </summary>
    public string? RpcUrl { get; set; }

    /// <summary>true = zapnout V1 Bezpečnost worker (default true). False = užitečné pro local dev bez RPC.</summary>
    public bool V1Enabled { get; set; } = true;

    /// <summary>true = zapnout V2 Dev Wallet worker (default true).</summary>
    public bool V2Enabled { get; set; } = true;

    /// <summary>true = použít Redis pro DevWalletCache (perzistentní mezi restarty).</summary>
    public bool UseRedisCache { get; set; }

    /// <summary>Redis connection string (pokud UseRedisCache=true). Default: localhost:6379.</summary>
    public string? RedisConnectionString { get; set; }
}
