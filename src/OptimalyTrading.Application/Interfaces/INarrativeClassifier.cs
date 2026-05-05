using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Klasifikuje token do Narrative podle Name + Symbol.
/// Deterministic keyword matching — žádný LLM, žádný I/O.
/// </summary>
public interface INarrativeClassifier
{
    Narrative Classify(string name, string symbol);
}
