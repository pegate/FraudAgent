// Review vakalarını sırayla ajanla çalıştırır; her sonucu hemen cache dosyasına yazar.
// Yeniden çalıştırınca hatasız kayıtlı vakalar atlanır (aynı vakaya ikinci istek atılmaz).

using System.Text.Json;
using System.Text.Json.Serialization;

public static class EvalRunner
{
    public static string MainPath => Path.Combine(Settings.FindRoot(), "data", "eval_results.json");
    public static string FailurePath => Path.Combine(Settings.FindRoot(), "data", "eval_failure_results.json");

    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };

    // Kural motorunun "Review" dediği işlemler (id sırasıyla)
    public static List<Transaction> ReviewCases(List<Transaction> all)
    {
        var engine = new RuleEngine(all);
        return all.Where(t => engine.Evaluate(t).Decision == Decision.Review).OrderBy(t => t.Id).ToList();
    }

    public static List<EvalRecord> Load(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<List<EvalRecord>>(File.ReadAllText(path), Json) ?? new() : new();

    public static async Task RunAsync(List<Transaction> all, List<Transaction> cases, FraudAgent agent,
                                      string path, Func<Transaction, FraudTools> makeTools)
    {
        var engine = new RuleEngine(all);
        var results = Load(path).ToDictionary(r => r.TransactionId);
        int index = 0;

        foreach (var tx in cases)
        {
            index++;
            if (results.TryGetValue(tx.Id, out var old) && old.Error is null) continue;   // cache'ten atla

            var record = new EvalRecord { TransactionId = tx.Id, GroundTruth = tx.GroundTruth, IsAmbiguous = tx.IsAmbiguous };
            int before = agent.RequestCount;
            try
            {
                var verdict = await agent.InvestigateAsync(tx, engine.Evaluate(tx), makeTools(tx));
                record.Verdict = verdict.Verdict;
                record.Reason = verdict.Reason;
                record.ToolCalls = verdict.ToolCallCount;
                record.Error = verdict.Error;
            }
            catch (DailyLimitReachedException ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine("Results so far are saved; run again to continue from where it stopped.");
                return;
            }
            catch (Exception ex)   // tek vakadaki hata diğerlerini durdurmaz
            {
                record.Error = $"Crash: {ex.GetType().Name}: {ex.Message}";
            }
            record.Requests = agent.RequestCount - before;

            results[tx.Id] = record;
            File.WriteAllText(path, JsonSerializer.Serialize(results.Values.OrderBy(r => r.TransactionId).ToList(), Json));
            Console.WriteLine($"[{index}/{cases.Count}] {tx.Id} -> {record.Verdict} ({record.ToolCalls} tools, {record.Requests} requests){(record.Error is null ? "" : " ERROR")}");

            await Task.Delay(2000);   // dakikalık limite takılmamak için
        }
    }
}
