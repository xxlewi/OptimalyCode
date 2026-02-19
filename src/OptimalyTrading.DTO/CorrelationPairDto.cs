namespace OptimalyTrading.DTO;

public class CorrelationPairDto
{
    public string Ticker { get; set; } = string.Empty;
    public double Correlation { get; set; }
    public string CorrelationFormatted { get; set; } = string.Empty;
    public string CorrelationWidthStyle { get; set; } = string.Empty;
    public string CorrelationLabel { get; set; } = string.Empty;
}
