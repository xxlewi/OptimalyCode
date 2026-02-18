namespace OptimalyTrading.Domain.Interfaces;

public interface ICorrelationService
{
    Task<(double[,] matrix, List<string> labels)> GetCorrelationMatrix(List<string> tickers, CancellationToken ct = default);

    Task<double> GetPairCorrelation(string ticker1, string ticker2, CancellationToken ct = default);
}
