using System.ComponentModel;

// Agent'ın kullanacağı salt-okunur araçlar: kart geçmişi, kart istatistikleri ve ülke riski.
// Her inceleme için yeni bir nesne yaratılır.

public record HistoryItem(string Id, decimal Amount, string Country, string MerchantCategory, DateTime Timestamp);
public record CardStats(int TransactionCount, decimal AverageAmount, decimal MaxAmount,
                        List<string> Countries, int TransactionsLast24h);
public record CountryRiskResult(string? Country, string? Risk, bool UsedByCardBefore, string? Error);

// Etiket sızıntısı olmasın diye hiçbir kayıtta GroundTruth veya IsAmbiguous alanı yoktur.
public class FraudTools
{
    readonly Transaction currentTx;
    readonly List<Transaction> previous;

    public FraudTools(List<Transaction> all, Transaction currentTx)
    {
        this.currentTx = currentTx;
        // Sadece aynı kartın, incelenen işlemden KESİNLİKLE ÖNCEKİ işlemleri görünür.
        // Gelecekteki veriye bakmak yasaktır (aksi halde agent cevabı önceden görmüş olur).
        previous = all.Where(t => t.CardId == currentTx.CardId && t.Timestamp < currentTx.Timestamp)
                      .OrderByDescending(t => t.Timestamp).ToList();
    }

    // Kartın önceki işlemlerinden en yeni maxItems tanesi (1-20 arasına çekilir)
    [Description("Returns the card's most recent previous transactions (newest first).")]
    public virtual List<HistoryItem> GetCardHistory([Description("How many transactions to return (1-20, default 10).")] int maxItems = 10) =>
        previous.Take(Math.Clamp(maxItems, 1, 20))
                .Select(t => new HistoryItem(t.Id, t.Amount, t.Country, t.MerchantCategory, t.Timestamp))
                .ToList();

    // Önceki işlemlerin özeti; geçmiş yoksa sıfır değerler döner
    [Description("Returns summary statistics of the card's previous transactions: count, average and max amount, countries used, transactions in the last 24 hours.")]
    public virtual CardStats GetCardStatistics() => new(
        previous.Count,
        previous.Count == 0 ? 0 : Math.Round(previous.Average(t => t.Amount), 2),
        previous.Count == 0 ? 0 : previous.Max(t => t.Amount),
        previous.Select(t => t.Country).Distinct().ToList(),
        previous.Count(t => t.Timestamp >= currentTx.Timestamp.AddHours(-24)));

    // Tool hatalarında exception fırlatılmaz; LLM hatayı görüp düzeltebilsin diye Error alanı doldurulur
    [Description("Returns the risk level (Low/Medium/High) of a country and whether this card used it before.")]
    public virtual CountryRiskResult GetCountryRisk([Description("Two-letter country code, e.g. TR.")] string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
            return new CountryRiskResult(null, null, false, "country is required (two-letter code, e.g. \"TR\").");

        country = country.Trim().ToUpperInvariant();
        return new CountryRiskResult(country, CountryRisk.GetRisk(country).ToString(),
                                     previous.Any(t => t.Country == country), null);
    }
}
