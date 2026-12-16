// Uygulamanın giriş noktası: şimdilik sadece basit bir konsol menüsü gösterir.
// Analiz ve değerlendirme özellikleri sonraki adımlarda eklenecek.

if (args.Length > 0) return await Research.Commands.Run(args);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== FraudAgent ===");
    Console.WriteLine("1) Analyze a transaction");
    Console.WriteLine("2) Run evaluation");
    Console.WriteLine("3) Generate synthetic data");
    Console.WriteLine("4) Run rule engine on dataset");
    Console.WriteLine("5) Show tool outputs for a transaction");
    Console.WriteLine("6) SE421 research commands");
    Console.WriteLine("0) Exit");
    Console.Write("Select: ");

    var choice = Console.ReadLine()?.Trim();

    // Girdi bittiyse (Ctrl+Z / pipe sonu) sonsuz döngüye girmemek için çık
    if (choice is null || choice == "0")
    {
        Console.WriteLine("Goodbye.");
        break;
    }

    switch (choice)
    {
        case "6":
            Console.WriteLine("Enter command: prompts, prepare, preflight, context SPLIT, freeze ID, run ID or demo");
            await Research.Commands.Run((Console.ReadLine() ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
            break;
        case "1":
            await AnalyzeAsync();
            break;
        case "2":
            await EvaluationMenuAsync();
            break;
        case "3":
            GenerateData();
            break;
        case "4":
            RunRules();
            break;
        case "5":
            ShowTools();
            break;
        default:
            Console.WriteLine("Invalid choice, please try again.");
            break;
    }
}

return 0;

// Sentetik veriyi üretip data/transactions.json dosyasına yazar ve özet basar
static void GenerateData()
{
    var path = Path.Combine(Settings.FindRoot(), "data", "transactions.json");
    var transactions = DataGenerator.Generate();
    TransactionStore.Save(transactions, path);

    Console.WriteLine($"Saved: {path}");
    Console.WriteLine($"Total transactions: {transactions.Count}");
    Console.WriteLine($"Legit: {transactions.Count(t => t.GroundTruth == GroundTruth.Legit)}");
    Console.WriteLine($"Fraud: {transactions.Count(t => t.GroundTruth == GroundTruth.Fraud)}");
    Console.WriteLine($"Ambiguous: {transactions.Count(t => t.IsAmbiguous)}");
    Console.WriteLine($"Cards: {transactions.Select(t => t.CardId).Distinct().Count()}");
}

// Kural motorunu tüm veri setine uygular; gruplara göre karar tablosunu ve kural sayılarını basar
static void RunRules()
{
    var transactions = TransactionStore.Load(Path.Combine(Settings.FindRoot(), "data", "transactions.json"));
    var engine = new RuleEngine(transactions);
    var results = transactions.Select(t => (Tx: t, Result: engine.Evaluate(t))).ToList();

    // Grup adı: gerçek etiket + belirsizlik durumu
    string Group(Transaction t) => (t.GroundTruth, t.IsAmbiguous) switch
    {
        (GroundTruth.Legit, false) => "Legit-normal",
        (GroundTruth.Legit, true) => "Legit-ambiguous",
        (GroundTruth.Fraud, false) => "Fraud-obvious",
        _ => "Fraud-ambiguous"
    };

    Console.WriteLine($"{"Group",-18}{"Approve",8}{"Review",8}{"Reject",8}");
    foreach (var name in new[] { "Legit-normal", "Legit-ambiguous", "Fraud-obvious", "Fraud-ambiguous" })
    {
        var rows = results.Where(r => Group(r.Tx) == name).ToList();
        int Count(Decision d) => rows.Count(r => r.Result.Decision == d);
        Console.WriteLine($"{name,-18}{Count(Decision.Approve),8}{Count(Decision.Review),8}{Count(Decision.Reject),8}");
    }

    Console.WriteLine("Triggered rules:");
    foreach (var g in results.SelectMany(r => r.Result.TriggeredRules).GroupBy(x => x).OrderBy(g => g.Key))
        Console.WriteLine($"  {g.Key}: {g.Count()}");
}

// Seçilen işlem için üç tool'u çalıştırıp çıktılarını JSON olarak yazdırır
static void ShowTools()
{
    var transactions = TransactionStore.Load(Path.Combine(Settings.FindRoot(), "data", "transactions.json"));
    Console.Write("Transaction Id (e.g. T0001): ");
    var id = Console.ReadLine()?.Trim();
    var tx = transactions.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    if (tx is null) { Console.WriteLine("Transaction not found."); return; }

    var tools = new FraudTools(transactions, tx);
    var json = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
    Console.WriteLine($"{tx.Id}: card {tx.CardId}, {tx.Amount} TL, {tx.Country}, {tx.MerchantCategory}, {tx.Timestamp:yyyy-MM-dd HH:mm}");
    Console.WriteLine("GetCardHistory(10):\n" + System.Text.Json.JsonSerializer.Serialize(tools.GetCardHistory(), json));
    Console.WriteLine("GetCardStatistics():\n" + System.Text.Json.JsonSerializer.Serialize(tools.GetCardStatistics(), json));
    Console.WriteLine($"GetCountryRisk(\"{tx.Country}\"):\n" + System.Text.Json.JsonSerializer.Serialize(tools.GetCountryRisk(tx.Country), json));
}

// Bir işlemi kural motoruyla değerlendirir; sonuç Review ise agent ile inceler
static async Task AnalyzeAsync()
{
    var transactions = TransactionStore.Load(Path.Combine(Settings.FindRoot(), "data", "transactions.json"));
    Console.Write("Transaction Id (e.g. T0001): ");
    var id = Console.ReadLine()?.Trim();
    var tx = transactions.FirstOrDefault(t => t.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
    if (tx is null) { Console.WriteLine("Transaction not found."); return; }

    var rules = new RuleEngine(transactions).Evaluate(tx);
    Console.WriteLine($"{tx.Id}: card {tx.CardId}, {tx.Amount} TL, {tx.Country}, {tx.MerchantCategory}, {tx.Timestamp:yyyy-MM-dd HH:mm}");
    Console.WriteLine($"Rule engine: {rules.Decision} [{string.Join(", ", rules.TriggeredRules)}]");
    if (rules.Decision != Decision.Review) { Console.WriteLine("Decided by rules, agent not needed."); return; }

    var settings = Settings.Load();
    if (settings is null) return;
    try
    {
        var agent = new FraudAgent(settings);
        int before = agent.RequestCount;
        var verdict = await agent.InvestigateAsync(tx, rules, new FraudTools(transactions, tx));
        Console.WriteLine($"Verdict: {verdict.Verdict}");
        Console.WriteLine($"Reason: {verdict.Reason}");
        Console.WriteLine($"Tool calls: {verdict.ToolCallCount}, API requests used: {agent.RequestCount - before}");
    }
    catch (DailyLimitReachedException ex)
    {
        Console.WriteLine(ex.Message);
    }
}

// Değerlendirme alt menüsü: ana değerlendirme, araç arızası testi veya sadece metrikler
static async Task EvaluationMenuAsync()
{
    var all = TransactionStore.Load(Path.Combine(Settings.FindRoot(), "data", "transactions.json"));
    Console.WriteLine("1) Main evaluation (resumable)");
    Console.WriteLine("2) Tool failure test");
    Console.WriteLine("3) Show metrics only (from cache, no requests)");
    Console.Write("Select: ");
    var choice = Console.ReadLine()?.Trim();

    if (choice is "1" or "2")
    {
        var settings = Settings.Load();
        if (settings is null) return;
        var agent = new FraudAgent(settings);
        if (choice == "1")
            await EvalRunner.RunAsync(all, EvalRunner.ReviewCases(all), agent, EvalRunner.MainPath, tx => new FraudTools(all, tx));
        else
            await FailureTest.RunAsync(all, agent);
        Console.WriteLine($"Responses containing <think>: {agent.ThinkResponses}");
    }
    if (choice is "1" or "2" or "3") EvalMetrics.WriteReport(all);
}
