// Tek bir kart işlemini temsil eder.

public enum GroundTruth { Legit, Fraud }

public class Transaction
{
    public string Id { get; set; } = "";          // "T0001" gibi
    public string CardId { get; set; } = "";
    public decimal Amount { get; set; }           // TL cinsinden
    public string Country { get; set; } = "";     // iki harfli ülke kodu
    public string MerchantCategory { get; set; } = "";
    public DateTime Timestamp { get; set; }

    // DİKKAT: GroundTruth ve IsAmbiguous sadece değerlendirme (evaluation) içindir.
    // Agent bu iki alanı ASLA görmemeli, yoksa cevabı bilerek karar vermiş olur.
    public GroundTruth GroundTruth { get; set; }
    public bool IsAmbiguous { get; set; }
}
