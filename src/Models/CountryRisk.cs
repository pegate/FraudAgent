// Ülke risk tablosu. Demo amaçlıdır, gerçek risk değerlendirmesi değildir.

public enum RiskLevel { Low, Medium, High }

public static class CountryRisk
{
    static readonly Dictionary<string, RiskLevel> Table = new()
    {
        ["TR"] = RiskLevel.Low,    ["DE"] = RiskLevel.Low,    ["NL"] = RiskLevel.Low,
        ["GB"] = RiskLevel.Low,    ["FR"] = RiskLevel.Low,
        ["ES"] = RiskLevel.Medium, ["IT"] = RiskLevel.Medium, ["GR"] = RiskLevel.Medium,
        ["AE"] = RiskLevel.Medium,
        ["NG"] = RiskLevel.High,   ["RU"] = RiskLevel.High,   ["ID"] = RiskLevel.High,
        ["VN"] = RiskLevel.High,
    };

    // Tabloda olmayan ülke Medium sayılır
    public static RiskLevel GetRisk(string country) =>
        Table.TryGetValue(country, out var risk) ? risk : RiskLevel.Medium;
}
