namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Tematická kategorie tokenu — určuje aplikovaný narrative multiplier.
/// 8 doc-compliant kategorií + None (token bez rozpoznatelného tématu).
/// Kategorizace je deterministic keyword-match na Name/Symbol (bez LLM).
/// </summary>
public enum NarrativeCategory
{
    /// <summary>Token nepatří do žádné rozpoznané kategorie → multiplier 1.0 (neutral).</summary>
    None = 0,

    /// <summary>Dog memes (BONK, WIF, FLOKI, MYRO, BONE).</summary>
    Dogs = 1,

    /// <summary>Cat memes (POPCAT, MEW).</summary>
    Cats = 2,

    /// <summary>AI agent / robot tokens (GOAT, ai16z, ELIZA).</summary>
    Ai = 3,

    /// <summary>Frog memes (PEPE, MOG).</summary>
    Frogs = 4,

    /// <summary>Politická memes (TRUMP, MAGA, KAMALA).</summary>
    Politics = 5,

    /// <summary>IP / character memes (SLERF, BRETT, WOJAK).</summary>
    IpCharacters = 6,

    /// <summary>Náboženské memes (JESUS, BUDDHA, GOD).</summary>
    Religion = 7,

    /// <summary>Food memes (PIZZA, BURGER, TACO).</summary>
    Food = 8
}
