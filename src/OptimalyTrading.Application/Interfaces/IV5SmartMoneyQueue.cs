using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IV5SmartMoneyQueue
{
    void Enqueue(V5CheckRequest request);
    int PendingCount { get; }
    int OverflowCount { get; }
    int DroppedDuplicates { get; }
}
