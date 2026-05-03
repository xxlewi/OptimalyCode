using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Web.Helpers;

public static class UiFormatters
{
    public static string ActionBadgeClass(DecisionAction a) =>
        a switch
        {
            DecisionAction.StrongBuy => "bg-green",
            DecisionAction.Buy => "bg-green-lt",
            DecisionAction.Watch => "bg-yellow-lt",
            DecisionAction.Skip => "bg-red-lt",
            DecisionAction.Disqualified => "bg-red",
            DecisionAction.Executing => "bg-blue",
            DecisionAction.Bought => "bg-cyan",
            DecisionAction.Analyzing => "bg-azure-lt",
            _ => "bg-secondary"
        };

    public static string ActionLabel(DecisionAction a) =>
        a switch
        {
            DecisionAction.StrongBuy => "STRONG BUY",
            DecisionAction.Buy => "BUY",
            DecisionAction.Watch => "WATCH",
            DecisionAction.Skip => "SKIP",
            DecisionAction.Disqualified => "VYŘAZEN",
            DecisionAction.Executing => "EXECUTING",
            DecisionAction.Bought => "BOUGHT",
            DecisionAction.Analyzing => "Analyzuji",
            _ => "Čeká"
        };

    public static string TrendIcon(ScoreTrend t) =>
        t switch
        {
            ScoreTrend.Rising => "↗",
            ScoreTrend.Stable => "→",
            ScoreTrend.Falling => "↘",
            _ => "—"
        };

    public static string TrendCss(ScoreTrend t) =>
        t switch
        {
            ScoreTrend.Rising => "text-green",
            ScoreTrend.Stable => "text-muted",
            ScoreTrend.Falling => "text-red",
            _ => "text-muted"
        };

    public static string ScoreColor(int? score) =>
        score switch
        {
            null => "text-muted",
            >= 100 => "text-green fw-bold",
            >= 75 => "text-green",
            >= 60 => "text-yellow",
            _ => "text-red"
        };

    public static string NarrativeLabel(Narrative n) =>
        n switch
        {
            Narrative.DogMemes => "🐕 Dog memes",
            Narrative.CatMemes => "🐈 Cat memes",
            Narrative.FrogMemes => "🐸 Frog memes",
            Narrative.AiAgents => "🤖 AI agenti",
            Narrative.Politics => "🗳️ Politika",
            Narrative.IpCharacters => "🎭 IP postavy",
            Narrative.GamingTokens => "🎮 Gaming",
            Narrative.FoodTokens => "🍕 Food",
            _ => "❓ Neznámé"
        };

    public static string ReasonLabel(RejectReason r) =>
        r switch
        {
            RejectReason.MintAuthorityNotRevoked => "Mint authority nezrušeno",
            RejectReason.FreezeAuthorityNotRevoked => "Freeze authority nezrušeno",
            RejectReason.Honeypot => "Honeypot",
            RejectReason.UnlockedLiquidity => "Likvidita nezamčená",
            RejectReason.SerialRugger => "Serial rugger",
            RejectReason.DevDumping => "Dev wallet prodává",
            RejectReason.BundlingDetected => "Bundling",
            RejectReason.SingleFunderConcentration => "Single funder",
            RejectReason.SybilPattern => "Sybil pattern",
            RejectReason.LowQualitySignals => "Nízké skóre",
            RejectReason.StagnantLiquidity => "Stagnující likvidita",
            _ => "Jiný důvod"
        };

    public static string FormatPrice(decimal price) =>
        price < 0.0001m ? $"${price:0.00000000}" : $"${price:0.000000}";

    public static string FormatMultiplier(decimal mult) => $"{mult:0.##}×";
}
