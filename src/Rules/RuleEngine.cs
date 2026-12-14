// Kural motoru: bir işleme ülke, tutar ve burst kurallarını uygular, karar ve tetiklenen kuralları döner.

public class RuleResult
{
    public Decision Decision { get; set; }
    public List<string> TriggeredRules { get; set; } = new();
}

public class RuleEngine
{
    // Eşikler (kolay değiştirilebilsin diye burada)
    const decimal HighAmountThreshold = 3000;   // TL
    const int BurstWindowMinutes = 10;
    const int BurstCount = 3;

    // Kart geçmişi (burst kuralı için): kart -> o kartın işlemleri
    readonly Dictionary<string, List<Transaction>> byCard;

    public RuleEngine(List<Transaction> all) =>
        byCard = all.GroupBy(t => t.CardId).ToDictionary(g => g.Key, g => g.ToList());

    public RuleResult Evaluate(Transaction tx)
    {
        var rules = new List<string>();

        // Ülke kuralı
        var risk = CountryRisk.GetRisk(tx.Country);
        if (risk == RiskLevel.High) rules.Add("HighRiskCountry");
        else if (risk == RiskLevel.Medium) rules.Add("MediumRiskCountry");

        // Tutar kuralı
        if (tx.Amount > HighAmountThreshold) rules.Add("HighAmount");

        // Burst kuralı: aynı kartın son BurstWindowMinutes dakikadaki işlem sayısı (tx dahil)
        var windowStart = tx.Timestamp.AddMinutes(-BurstWindowMinutes);
        int recent = byCard[tx.CardId].Count(t => t.Timestamp >= windowStart && t.Timestamp <= tx.Timestamp);
        if (recent >= BurstCount) rules.Add("Burst");

        // Karar politikası
        var decision = Decision.Review;
        if (rules.Count == 0) decision = Decision.Approve;
        else if (rules.Contains("HighRiskCountry") && (rules.Contains("HighAmount") || rules.Contains("Burst")))
            decision = Decision.Reject;

        return new RuleResult { Decision = decision, TriggeredRules = rules };
    }
}
