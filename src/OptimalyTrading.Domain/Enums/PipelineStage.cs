namespace OptimalyTrading.Domain.Enums;

public enum PipelineStage
{
    Firehose = 0,
    QuickFilter = 1,
    Analysis = 2,
    Decision = 3,
    Execution = 4,
    /// <summary>V1 fail — security gate (mint authority, freeze, honeypot, RPC unavailable).</summary>
    Dropped = 5,
    ActivePosition = 6,
    Closed = 7,
    /// <summary>V1 pass + analýza dala Skip (FinalScore &lt; 60). Token byl bezpečný ale slabé skóre.</summary>
    Eliminated = 8
}
