using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OptimalyTrading.Domain.Models;

public class FundamentalData
{
    public FundamentalData()
    {
        UpdatedAt = DateTime.UtcNow;
    }

    [Key]
    public int Id { get; set; }
    [ForeignKey(nameof(Instrument))]
    public int InstrumentId { get; set; }
    public decimal? PE { get; set; }
    public decimal? PEG { get; set; }
    public decimal? DebtToEquity { get; set; }
    public decimal? Revenue { get; set; }
    public decimal? FreeCashFlow { get; set; }
    public decimal? EPS { get; set; }
    [Required]
    public DateTime UpdatedAt { get; set; }

    public Instrument? Instrument { get; set; }
}
