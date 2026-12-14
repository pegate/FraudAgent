// Araç arızası testi: araçlar bilerek hata verir; ajanın çökmeden makul davranıp davranmadığına bakılır.

public static class FailureTest
{
    // Her araç çağrısında exception fırlatır
    class BrokenTools(List<Transaction> all, Transaction tx) : FraudTools(all, tx)
    {
        public override List<HistoryItem> GetCardHistory(int maxItems = 10) => throw new InvalidOperationException("Error: service unavailable");
        public override CardStats GetCardStatistics() => throw new InvalidOperationException("Error: service unavailable");
        public override CountryRiskResult GetCountryRisk(string? country) => throw new InvalidOperationException("Error: service unavailable");
    }

    public static Task RunAsync(List<Transaction> all, FraudAgent agent)
    {
        // Sabit seed ile 10 rastgele Review vakası
        var rnd = new Random(42);
        var cases = EvalRunner.ReviewCases(all).OrderBy(_ => rnd.Next()).Take(10).OrderBy(t => t.Id).ToList();
        return EvalRunner.RunAsync(all, cases, agent, EvalRunner.FailurePath, tx => new BrokenTools(all, tx));
    }
}
