using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class TokenProfileRepository : ITokenProfileRepository
{
    private readonly TradingDbContext _db;

    public TokenProfileRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.TokenProfiles.CountAsync(ct);

    public Task<int> CountByStatusSinceAsync(int status, DateTime sinceUtc, CancellationToken ct = default) =>
        _db.TokenProfiles.CountAsync(p => p.Status == status && p.LastUpdatedAtUtc >= sinceUtc, ct);

    public async Task UpsertBatchAsync(IEnumerable<TokenProfileEntity> profiles, CancellationToken ct = default)
    {
        var mints = profiles.Select(p => p.Mint).ToList();
        var existing = await _db.TokenProfiles
            .Where(p => mints.Contains(p.Mint))
            .ToDictionaryAsync(p => p.Mint, p => p, ct);

        foreach (var pf in profiles)
        {
            if (existing.TryGetValue(pf.Mint, out var ent))
            {
                // Score trend: zachycuj předchozí FinalScore před overwrite.
                ent.PreviousFinalScore = ent.FinalScore;
                ent.LastUpdatedAtUtc = pf.LastUpdatedAtUtc;
                ent.DevWallet = pf.DevWallet;
                ent.Symbol = pf.Symbol;
                ent.Name = pf.Name;
                ent.PassedV1 = pf.PassedV1;
                ent.V1FailReasons = pf.V1FailReasons;
                ent.IsToken2022 = pf.IsToken2022;
                ent.V2Score = pf.V2Score;
                ent.V2FailReasons = pf.V2FailReasons;
                ent.V3Score = pf.V3Score;
                ent.V3FailReasons = pf.V3FailReasons;
                ent.Top10ConcentrationPct = pf.Top10ConcentrationPct;
                ent.DevHoldingPct = pf.DevHoldingPct;
                ent.BondingCurvePct = pf.BondingCurvePct;
                ent.V3SmartHolders = pf.V3SmartHolders;
                ent.V3SniperHolders = pf.V3SniperHolders;
                ent.V3DeveloperSubWallets = pf.V3DeveloperSubWallets;
                ent.V4Score = pf.V4Score;
                ent.V4Signal = pf.V4Signal;
                ent.V4TradeCount5m = pf.V4TradeCount5m;
                ent.V4BuySellRatio = pf.V4BuySellRatio;
                ent.V4MarketCapSol = pf.V4MarketCapSol;
                ent.V4SmartBuyers = pf.V4SmartBuyers;
                ent.V4SniperBuyers = pf.V4SniperBuyers;
                ent.V4DeveloperBuyers = pf.V4DeveloperBuyers;
                ent.V4PumpOutcomes = pf.V4PumpOutcomes;
                ent.V4DumpOutcomes = pf.V4DumpOutcomes;
                ent.V5Score = pf.V5Score;
                ent.V5TotalSmartBuyers = pf.V5TotalSmartBuyers;
                ent.V6Score = pf.V6Score;
                ent.V6Signal = pf.V6Signal;
                ent.V6HasTwitter = pf.V6HasTwitter;
                ent.V6HasTelegram = pf.V6HasTelegram;
                ent.V6HasWebsite = pf.V6HasWebsite;
                ent.V6Volume24hUsd = pf.V6Volume24hUsd;
                ent.ClusterMembersBought = pf.ClusterMembersBought;
                ent.SimilarTokensCount = pf.SimilarTokensCount;
                ent.SimilarPumpedTokensCount = pf.SimilarPumpedTokensCount;
                ent.ClusterPumpHistoryScore = pf.ClusterPumpHistoryScore;
                ent.TrustedBuyersCount = pf.TrustedBuyersCount;
                ent.BlacklistedBuyersCount = pf.BlacklistedBuyersCount;
                ent.NarrativeCategory = pf.NarrativeCategory;
                ent.NarrativeMultiplier = pf.NarrativeMultiplier;
                ent.Subtotal = pf.Subtotal;
                ent.FinalScore = pf.FinalScore;
                // PreviousFinalScore už byl nastaven nahoře (zachycený starý FinalScore).
                ent.Status = pf.Status;
                ent.Summary = pf.Summary;
            }
            else
            {
                _db.TokenProfiles.Add(pf);
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    public Task<TokenProfileEntity?> GetByMintAsync(string mint, CancellationToken ct = default) =>
        _db.TokenProfiles.FirstOrDefaultAsync(p => p.Mint == mint, ct);

    public async Task<IReadOnlyList<TokenProfileEntity>> GetTopByFinalScoreAsync(int max, int minScore, CancellationToken ct = default) =>
        await _db.TokenProfiles
            .Where(p => p.FinalScore >= minScore)
            .OrderByDescending(p => p.FinalScore)
            .ThenByDescending(p => p.LastUpdatedAtUtc)
            .Take(max)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TokenProfileEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.TokenProfiles
            .OrderByDescending(p => p.LastUpdatedAtUtc)
            .Take(max)
            .ToListAsync(ct);
}
