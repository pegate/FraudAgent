// Uygulamanın giriş noktası: şimdilik sadece basit bir konsol menüsü gösterir.
// Analiz ve değerlendirme özellikleri sonraki adımlarda eklenecek.

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== FraudAgent ===");
    Console.WriteLine("1) Analyze a transaction (coming soon)");
    Console.WriteLine("2) Run evaluation (coming soon)");
    Console.WriteLine("3) Generate synthetic data");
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
        case "1":
            Console.WriteLine("Transaction analysis is not implemented yet.");
            break;
        case "2":
            Console.WriteLine("Evaluation is not implemented yet.");
            break;
        case "3":
            GenerateData();
            break;
        default:
            Console.WriteLine("Invalid choice, please try again.");
            break;
    }
}

// Sentetik veriyi üretip data/transactions.json dosyasına yazar ve özet basar
static void GenerateData()
{
    var path = Path.Combine(FindRoot(), "data", "transactions.json");
    var transactions = DataGenerator.Generate();
    TransactionStore.Save(transactions, path);

    Console.WriteLine($"Saved: {path}");
    Console.WriteLine($"Total transactions: {transactions.Count}");
    Console.WriteLine($"Legit: {transactions.Count(t => t.GroundTruth == GroundTruth.Legit)}");
    Console.WriteLine($"Fraud: {transactions.Count(t => t.GroundTruth == GroundTruth.Fraud)}");
    Console.WriteLine($"Ambiguous: {transactions.Count(t => t.IsAmbiguous)}");
    Console.WriteLine($"Cards: {transactions.Select(t => t.CardId).Distinct().Count()}");
}

// Çalışma klasöründen bağımsız olarak proje kökünü bulur:
// derleme çıktısından yukarı doğru çıkıp src/FraudAgent.csproj içeren klasörü arar
static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "src", "FraudAgent.csproj")))
        dir = dir.Parent;
    return dir?.FullName ?? throw new DirectoryNotFoundException("Project root not found.");
}
