namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Funder-funded edge — kdo poslal počáteční SOL na nový wallet.
/// "Wallet X dostal první SOL od Wallet Y" = network proof of relationship.
///
/// Detection use case (rug ring proof):
///   3+ Developer wallets funded ze stejného source = literal coordinated rug ring
/// (ne heuristika, on-chain proof).
///
/// Source: Solana RPC getSignaturesForAddress + parse oldest transaction
/// pro daný wallet, najít first incoming SOL transfer.
/// </summary>
public sealed class WalletFunderEdgeEntity
{
    public long Id { get; set; }

    /// <summary>Wallet co byl funded (recipient).</summary>
    public string FundedWallet { get; set; } = "";

    /// <summary>Wallet co poslal počáteční SOL (sender / funder).</summary>
    public string FunderWallet { get; set; } = "";

    /// <summary>Částka SOL z prvního transferu.</summary>
    public decimal AmountSol { get; set; }

    /// <summary>Solana slot kdy proběhl funding tx.</summary>
    public long? FundedAtSlot { get; set; }

    /// <summary>Block time funding tx.</summary>
    public DateTime? FundedAtUtc { get; set; }

    /// <summary>Kdy jsme tracked (RPC query timestamp).</summary>
    public DateTime DiscoveredAtUtc { get; set; }

    /// <summary>Volitelná chyba RPC (pokud query selhal).</summary>
    public string? Error { get; set; }
}
