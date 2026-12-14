// Agent'ın bir işlem hakkında verdiği sonuç.

public class AgentVerdict
{
    public string Verdict { get; set; } = "Uncertain";   // "Approve", "Reject" veya "Uncertain"
    public string Reason { get; set; } = "";
    public int ToolCallCount { get; set; }
}
