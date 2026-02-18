// MOCK DATA - Replace with real implementation in production
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockMarketRegimeService : IMarketRegimeService
{
    public Task<MarketRegime?> GetCurrentRegimeAsync(CancellationToken ct = default)
    {
        var regime = new MarketRegime
        {
            Id = 1,
            RegimeType = MarketRegimeType.RiskOn,
            VIX = 14.2m,
            VIXChange = -0.5m,
            SPYValue = 520.30m,
            SPYChange = 0.8m,
            DXYValue = 103.2m,
            DXYChange = -0.3m,
            Timestamp = DateTime.UtcNow,
            Notes = "RISK-ON: VIX low, SPY gaining, DXY weakening"
        };

        return Task.FromResult<MarketRegime?>(regime);
    }

    public Task<List<SectorPerformance>> GetSectorsAsync(CancellationToken ct = default)
    {
        var sectors = new List<SectorPerformance>
        {
            new SectorPerformance { Id = 1,  ETFTicker = "XLK",  SectorName = "Technology",       ChangePercent =  2.1m, Momentum =  21m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 2,  ETFTicker = "XLC",  SectorName = "Communication",    ChangePercent =  1.8m, Momentum =  18m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 3,  ETFTicker = "XLF",  SectorName = "Financials",       ChangePercent =  0.9m, Momentum =   9m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 4,  ETFTicker = "XLV",  SectorName = "Healthcare",       ChangePercent =  0.5m, Momentum =   5m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 5,  ETFTicker = "XLI",  SectorName = "Industrials",      ChangePercent =  0.3m, Momentum =   3m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 6,  ETFTicker = "XLY",  SectorName = "Consumer Discr.",  ChangePercent =  0.2m, Momentum =   2m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 7,  ETFTicker = "XLP",  SectorName = "Staples",          ChangePercent = -0.1m, Momentum =  -1m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 8,  ETFTicker = "XLRE", SectorName = "Real Estate",      ChangePercent = -0.4m, Momentum =  -4m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 9,  ETFTicker = "XLU",  SectorName = "Utilities",        ChangePercent = -0.8m, Momentum =  -8m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 10, ETFTicker = "XLB",  SectorName = "Materials",        ChangePercent = -1.2m, Momentum = -12m, Timestamp = DateTime.UtcNow },
            new SectorPerformance { Id = 11, ETFTicker = "XLE",  SectorName = "Energy",           ChangePercent = -1.5m, Momentum = -15m, Timestamp = DateTime.UtcNow },
        };

        // Seřazeno sestupně podle Change% (od nejsilnějšího po nejslabší)
        sectors = sectors.OrderByDescending(s => s.ChangePercent).ToList();

        return Task.FromResult(sectors);
    }
}
