namespace OptimalyTrading.Domain.Enums;

public enum PositionStatus
{
    Open = 0,
    Closed = 1,
    Failed = 2
}

public enum ExecutionMode
{
    DryRun = 0,
    Real = 1,
    Manual = 2
}
