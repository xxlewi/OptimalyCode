using OptimalyTrading.Domain.Interfaces;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockCorrelationService : ICorrelationService
{
    private static readonly List<string> MajorPairs = new()
    {
        "EUR/USD", "GBP/USD", "USD/JPY", "USD/CHF", "AUD/USD", "USD/CAD", "NZD/USD"
    };

    private static readonly double[,] StaticMatrix = new double[7, 7]
    {
        // EUR/USD, GBP/USD, USD/JPY, USD/CHF, AUD/USD, USD/CAD, NZD/USD
        {  1.00,    0.85,   -0.62,   -0.95,    0.55,    -0.48,    0.52 }, // EUR/USD
        {  0.85,    1.00,   -0.55,   -0.82,    0.48,    -0.42,    0.45 }, // GBP/USD
        { -0.62,   -0.55,    1.00,    0.68,   -0.45,     0.52,   -0.42 }, // USD/JPY
        { -0.95,   -0.82,    0.68,    1.00,   -0.50,     0.45,   -0.48 }, // USD/CHF
        {  0.55,    0.48,   -0.45,   -0.50,    1.00,    -0.38,    0.75 }, // AUD/USD
        { -0.48,   -0.42,    0.52,    0.45,   -0.38,     1.00,   -0.35 }, // USD/CAD
        {  0.52,    0.45,   -0.42,   -0.48,    0.75,    -0.35,    1.00 }  // NZD/USD
    };

    public Task<(double[,] matrix, List<string> labels)> GetCorrelationMatrix(List<string> tickers, CancellationToken ct = default)
    {
        if (tickers == null || tickers.Count == 0)
        {
            return Task.FromResult((StaticMatrix, MajorPairs));
        }

        var filteredIndices = tickers
            .Select(t => MajorPairs.IndexOf(t))
            .Where(i => i >= 0)
            .ToList();

        if (filteredIndices.Count == 0)
        {
            return Task.FromResult((StaticMatrix, MajorPairs));
        }

        var size = filteredIndices.Count;
        var filteredMatrix = new double[size, size];
        var filteredLabels = new List<string>();

        for (int i = 0; i < size; i++)
        {
            filteredLabels.Add(MajorPairs[filteredIndices[i]]);
            for (int j = 0; j < size; j++)
            {
                filteredMatrix[i, j] = StaticMatrix[filteredIndices[i], filteredIndices[j]];
            }
        }

        return Task.FromResult((filteredMatrix, filteredLabels));
    }

    public Task<double> GetPairCorrelation(string ticker1, string ticker2, CancellationToken ct = default)
    {
        var index1 = MajorPairs.IndexOf(ticker1);
        var index2 = MajorPairs.IndexOf(ticker2);

        if (index1 < 0 || index2 < 0)
        {
            return Task.FromResult(0.0);
        }

        return Task.FromResult(StaticMatrix[index1, index2]);
    }
}
