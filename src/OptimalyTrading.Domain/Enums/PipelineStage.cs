namespace OptimalyTrading.Domain.Enums;

public enum PipelineStage
{
    Firehose = 0,
    QuickFilter = 1,
    Analysis = 2,
    Decision = 3,
    Execution = 4,
    Dropped = 5,
    ActivePosition = 6,
    Closed = 7
}
