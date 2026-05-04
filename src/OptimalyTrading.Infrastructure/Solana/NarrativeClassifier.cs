using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Keyword-based classifier per docs/01-DETEKCE/07-narrative-rotace.md.
/// Bez LLM (rychlost + deterministic + žádné cost) — keyword tables jsou sdílené napříč docs.
///
/// Match logic: lowercase Name + Symbol, hledáme libovolný keyword v rámci řetězce.
/// Pořadí kategorií = priorita (specifické před obecnými): Frogs/Politics/IpCharacters/Religion/Food
/// před Dogs/Cats/Ai (např. "pepe-dog" → Frogs přednost).
/// </summary>
public sealed class NarrativeClassifier : INarrativeClassifier
{
    // Pořadí: specifické (víc unique slov) → generická (matchují víc tokenů).
    private static readonly (NarrativeCategory Category, string[] Keywords)[] CategoryKeywords =
    {
        (NarrativeCategory.Politics, new[] { "trump", "biden", "kamala", "maga", "election", "vote", "potus", "harris" }),
        (NarrativeCategory.Religion, new[] { "jesus", "buddha", "allah", "messiah", "christ", "satan", "demon", "angel" }),
        (NarrativeCategory.IpCharacters, new[] { "slerf", "brett", "wojak", "chad", "doomer", "boomer", "zoomer", "anon" }),
        (NarrativeCategory.Frogs, new[] { "pepe", "frog", "toad", "kek", "mog" }),
        (NarrativeCategory.Cats, new[] { "popcat", "kitten", "meow", "kitty", "neko", "cat" }),
        (NarrativeCategory.Dogs, new[] { "shiba", "doge", "bonk", "puppy", "wif", "floki", "dog" }),
        (NarrativeCategory.Ai, new[] { "ai16z", "agent", "neural", "robot", "android", "llm", "gpt", "ai" }),
        (NarrativeCategory.Food, new[] { "pizza", "burger", "taco", "sushi", "donut", "ramen", "kebab" })
    };

    public NarrativeCategory Classify(string name, string symbol)
    {
        if (string.IsNullOrWhiteSpace(name) && string.IsNullOrWhiteSpace(symbol))
            return NarrativeCategory.None;

        var haystack = ((name ?? "") + " " + (symbol ?? "")).ToLowerInvariant();

        foreach (var (category, keywords) in CategoryKeywords)
        {
            foreach (var kw in keywords)
            {
                if (haystack.Contains(kw, StringComparison.Ordinal))
                {
                    return category;
                }
            }
        }

        return NarrativeCategory.None;
    }
}
