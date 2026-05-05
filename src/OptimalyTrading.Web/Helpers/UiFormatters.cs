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
            DecisionAction.Analyzing => "počítám score…",
            DecisionAction.Pending => "analyzuji…",
            _ => "analyzuji…"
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

    /// <summary>Color pro finální score 0-15.</summary>
    public static string ScoreColor(double? score) =>
        score switch
        {
            null => "text-muted",
            >= 10 => "text-green fw-bold",
            >= 7.5 => "text-green",
            >= 5 => "text-yellow",
            _ => "text-red"
        };

    /// <summary>CSS class pro final score badge.</summary>
    public static string FinalScoreClass(double? score) =>
        score switch
        {
            null => "final-score final-score-empty",
            >= 10 => "final-score final-score-strong",
            >= 7.5 => "final-score final-score-buy",
            >= 5 => "final-score final-score-watch",
            _ => "final-score final-score-skip"
        };

    /// <summary>Color pro vrstvu 0-10 (V2-V6) — gradient zelená→červená.</summary>
    public static string LayerScoreColor(int score) =>
        score switch
        {
            >= 9 => "score-cell score-9-10",
            >= 7 => "score-cell score-7-8",
            >= 5 => "score-cell score-5-6",
            >= 3 => "score-cell score-3-4",
            > 0 => "score-cell score-1-2",
            _ => "score-cell score-empty"
        };

    /// <summary>Format finálního score 0-15 jako "12.4".</summary>
    public static string FormatFinalScore(double? score) =>
        score is null ? "—" : score.Value.ToString("0.0");

    public static string NarrativeLabel(Narrative n) =>
        n switch
        {
            Narrative.Dogs => "🐕 Dog memes",
            Narrative.Cats => "🐈 Cat memes",
            Narrative.Frogs => "🐸 Frog memes",
            Narrative.Ai => "🤖 AI agenti",
            Narrative.Politics => "🗳️ Politika",
            Narrative.IpCharacters => "🎭 IP postavy",
            Narrative.Religion => "🛐 Religion",
            Narrative.Food => "🍕 Food",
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
            RejectReason.RpcUnavailable => "RPC nedostupné",
            RejectReason.InvalidLayout => "Neplatný layout",
            RejectReason.QueueOverflow => "Queue overflow",
            _ => "Jiný důvod"
        };

    public static string FormatPrice(decimal price) =>
        price < 0.0001m ? $"${price:0.00000000}" : $"${price:0.000000}";

    public static string FormatMultiplier(decimal mult) => $"{mult:0.##}×";

    /// <summary>CSS class pro multiplier badge (stejný gradient jako final score).</summary>
    public static string MultiplierClass(decimal multi) =>
        (double)multi switch
        {
            >= 5 => "final-score final-score-strong",
            >= 2 => "final-score final-score-buy",
            >= 1 => "final-score final-score-watch",
            _ => "final-score final-score-skip"
        };

    /// <summary>CSS class pro P&L cell — barevné dle profitability.</summary>
    public static string PnLClass(decimal pnl) =>
        pnl switch
        {
            >= 50m => "score-cell score-9-10",
            >= 10m => "score-cell score-7-8",
            >= 1m => "score-cell score-5-6",
            > -5m => "score-cell score-empty",
            > -20m => "score-cell score-3-4",
            _ => "score-cell score-1-2"
        };

    /// <summary>Smart money exit severity: ✅ / ⚠️ / 🚨.</summary>
    public static string SmartMoneyExitIcon(int exited, int original)
    {
        if (original == 0) return "—";
        var ratio = (double)exited / original;
        return ratio switch
        {
            >= 0.66 => "🚨",
            >= 0.33 => "⚠️",
            > 0 => "ℹ️",
            _ => "✅"
        };
    }

    public static string SmartMoneyExitClass(int exited, int original)
    {
        if (original == 0) return "text-muted";
        var ratio = (double)exited / original;
        return ratio switch
        {
            >= 0.66 => "text-red fw-bold",
            >= 0.33 => "text-yellow",
            > 0 => "text-azure",
            _ => "text-green"
        };
    }

    /// <summary>Label rating rozhodnutí.</summary>
    public static string RatingLabel(DecisionRating r) =>
        r switch
        {
            DecisionRating.CorrectBuy => "✅ Správný BUY",
            DecisionRating.FailedBuy => "❌ FAIL BUY",
            DecisionRating.CorrectSkip => "✅ Správný SKIP",
            DecisionRating.MissedGem => "💎 MISS",
            _ => "⏳ Pending"
        };

    public static string RatingShortLabel(DecisionRating r) =>
        r switch
        {
            DecisionRating.CorrectBuy => "Správně koupili",
            DecisionRating.FailedBuy => "FAIL — koupili a prohráli",
            DecisionRating.CorrectSkip => "Správně skipnuli",
            DecisionRating.MissedGem => "MISS — skipnuli ale udělalo gem",
            _ => "Pending"
        };

    public static string RatingClass(DecisionRating r) =>
        r switch
        {
            DecisionRating.CorrectBuy => "rating-correct-buy",
            DecisionRating.FailedBuy => "rating-failed-buy",
            DecisionRating.CorrectSkip => "rating-correct-skip",
            DecisionRating.MissedGem => "rating-missed-gem",
            _ => "rating-pending"
        };

    public static string PeakMultiplierClass(decimal multi) =>
        (double)multi switch
        {
            >= 50 => "score-cell score-9-10",
            >= 10 => "score-cell score-7-8",
            >= 2 => "score-cell score-5-6",
            >= 1 => "score-cell score-empty",
            _ => "score-cell score-1-2"
        };
}
