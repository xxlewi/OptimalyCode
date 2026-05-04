using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Klasifikuje token do NarrativeCategory podle Name + Symbol.
/// Deterministic keyword matching — žádný LLM, žádný I/O.
/// </summary>
public interface INarrativeClassifier
{
    NarrativeCategory Classify(string name, string symbol);
}
