// Uygulamanın giriş noktası: şimdilik sadece basit bir konsol menüsü gösterir.
// Analiz ve değerlendirme özellikleri sonraki adımlarda eklenecek.

while (true)
{
    Console.WriteLine();
    Console.WriteLine("=== FraudAgent ===");
    Console.WriteLine("1) Analyze a transaction (coming soon)");
    Console.WriteLine("2) Run evaluation (coming soon)");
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
        default:
            Console.WriteLine("Invalid choice, please try again.");
            break;
    }
}
