using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Persistence;

/// <summary>
/// Aggregator přes 3 phase tabulky. Vrátí poslední check per fáze v 1 query (pres CTE).
/// Použito pro Phase 7 buy decision + UI per-token detail view.
/// </summary>
public sealed class TokenScoreAggregator : ITokenScoreAggregator
{
    private readonly TradingDbContext _db;

    public TokenScoreAggregator(TradingDbContext db)
    {
        _db = db;
    }

    public async Task<TokenScoreSheet?> GetScoreSheetAsync(string mint, CancellationToken ct = default)
    {
        // Per fáze: získat NEJNOVĚJŠÍ check pro daný mint.
        var v1 = await _db.V1SecurityChecks
            .Where(x => x.Mint == mint)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Select(x => new { x.PassedV1, x.FailReasons, x.CheckedAtUtc })
            .FirstOrDefaultAsync(ct);

        var v2 = await _db.V2DevWalletChecks
            .Where(x => x.Mint == mint)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Select(x => new { x.Score, x.FailReasons, x.CheckedAtUtc, x.DevWallet })
            .FirstOrDefaultAsync(ct);

        var v3 = await _db.V3HoldersChecks
            .Where(x => x.Mint == mint)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Select(x => new { x.Score, x.FailReasons, x.CheckedAtUtc, x.DevWallet })
            .FirstOrDefaultAsync(ct);

        if (v1 == null && v2 == null && v3 == null) return null;

        var devWallet = v2?.DevWallet ?? v3?.DevWallet;

        return new TokenScoreSheet(
            Mint: mint,
            DevWallet: devWallet,
            V1Passed: v1?.PassedV1,
            V1FailReasons: v1?.FailReasons,
            V2Score: v2?.Score,
            V2FailReasons: v2?.FailReasons,
            V3Score: v3?.Score,
            V3FailReasons: v3?.FailReasons,
            V1CheckedAtUtc: v1?.CheckedAtUtc,
            V2CheckedAtUtc: v2?.CheckedAtUtc,
            V3CheckedAtUtc: v3?.CheckedAtUtc
        );
    }
}
