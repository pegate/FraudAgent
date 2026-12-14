// Ajanın tek bir Review vakasındaki sonucu (cache dosyasına yazılır).
// GroundTruth ve IsAmbiguous ajana gönderilmez, sadece skorlamada kullanılır.

public class EvalRecord
{
    public string TransactionId { get; set; } = "";
    public GroundTruth GroundTruth { get; set; }
    public bool IsAmbiguous { get; set; }
    public string Verdict { get; set; } = "Uncertain";   // Approve / Reject / Uncertain
    public string Reason { get; set; } = "";
    public int ToolCalls { get; set; }
    public int Requests { get; set; }
    public string? Error { get; set; }                    // doluysa sonuç geçersizdir, yeniden denenir
}
