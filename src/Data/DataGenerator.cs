// Sentetik kart işlemleri üretir. Sabit tohum (42) kullanıldığı için sonuç her seferinde aynıdır.
// Dağılım: ~%60 normal, ~%15 açık sahtecilik, ~%25 belirsiz; her kartın senaryodan önce normal geçmişi vardır (meşru ama şüpheli görünen / sinsi sahtecilik).

public static class DataGenerator
{
    // Kart profili: tipik tutar ve sık kullanılan kategoriler
    record Card(string Id, decimal Typical, string[] Categories);

    static readonly string[] AllCategories =
        { "Grocery", "Fuel", "Restaurant", "Clothing", "Electronics", "Travel", "Pharmacy", "Entertainment" };
    static readonly string[] HighRisk = { "NG", "RU", "ID", "VN" };
    static readonly string[] MediumRisk = { "ES", "IT", "GR", "AE" };
    static readonly string[] TripCountries = { "DE", "NL", "GB", "FR", "ES", "IT" };

    // Tekrarlanabilirlik için "şimdi" yerine sabit bir bitiş tarihi kullanılır
    static readonly DateTime End = new(2026, 12, 1);

    // Süre 60 gündür: ilk yarı (30-59 gün önce) geçmiş, ikinci yarı (0-29 gün önce) senaryo dönemi
    public static List<Transaction> Generate(int seed = 42)
    {
        var rnd = new Random(seed);
        var list = new List<Transaction>();

        var cards = Enumerable.Range(1, 30).Select(i => new Card(
            $"C{i:D3}",
            rnd.Next(100, 1500),
            AllCategories.OrderBy(_ => rnd.Next()).Take(3).ToArray())).ToList();

        // --- Yardımcı yerel fonksiyonlar ---
        Card RandomCard() => cards[rnd.Next(cards.Count)];
        T Pick<T>(T[] items) => items[rnd.Next(items.Length)];
        decimal Scale(Card c, double min, double max) =>
            Math.Round(c.Typical * (decimal)(min + rnd.NextDouble() * (max - min)), 2);
        // fromDay..toDay: kaç gün önce (toDay dahil değil)
        DateTime RandomTime(int fromDay, int toDay, int fromHour, int toHour) =>
            End.AddDays(-rnd.Next(fromDay, toDay)).AddHours(rnd.Next(fromHour, toHour)).AddMinutes(rnd.Next(60));
        void Add(Card c, decimal amount, string country, string category, DateTime time,
                 GroundTruth truth, bool ambiguous = false) =>
            list.Add(new Transaction
            {
                CardId = c.Id, Amount = amount, Country = country, MerchantCategory = category,
                Timestamp = time, GroundTruth = truth, IsAmbiguous = ambiguous
            });

        // 1) Taban geçmiş: her kart için ilk yarıda 6-8 normal işlem (ev ülkesi, tipik tutar)
        foreach (var c in cards)
            for (int i = rnd.Next(6, 9); i > 0; i--)
                Add(c, Scale(c, 0.6, 1.5), "TR", Pick(c.Categories), RandomTime(30, 60, 8, 22), GroundTruth.Legit);

        // 2) İkinci yarıda ek normal işlemler
        for (int i = 0; i < 10; i++)
        {
            var c = RandomCard();
            Add(c, Scale(c, 0.6, 1.5), "TR", Pick(c.Categories), RandomTime(0, 30, 8, 22), GroundTruth.Legit);
        }

        // 3) Açık sahtecilik (ikinci yarı): yüksek riskli ülkede 4-6 ardışık işlem (10 dk içinde)
        for (int i = 0; i < 8; i++)
        {
            var c = RandomCard();
            var country = Pick(HighRisk);
            var start = RandomTime(0, 30, 0, 24);
            int count = rnd.Next(4, 7);
            for (int j = 0; j < count; j++)
                Add(c, Scale(c, 1, 3), country, Pick(AllCategories),
                    start.AddMinutes(j * rnd.Next(1, 3)), GroundTruth.Fraud);
        }
        // ... ve yüksek riskli ülkede tipik tutarın çok üstünde tekil işlemler
        for (int i = 0; i < 20; i++)
        {
            var c = RandomCard();
            Add(c, Scale(c, 8, 15), Pick(HighRisk), Pick(AllCategories), RandomTime(0, 30, 0, 24), GroundTruth.Fraud);
        }

        // 4a) Belirsiz ama meşru: yurt dışı seyahat (aynı ülkede 3 işlem, 1-2 gün içinde)
        for (int i = 0; i < 10; i++)
        {
            var c = RandomCard();
            var country = Pick(TripCountries);
            var time = RandomTime(3, 30, 8, 14);   // en az 3 gün önce: seyahat bitiş tarihini aşmasın
            for (int j = 0; j < 3; j++)
            {
                Add(c, Scale(c, 0.8, 2), country, Pick(c.Categories), time, GroundTruth.Legit, true);
                time = time.AddHours(rnd.Next(6, 20));
            }
        }
        // 4a) Belirsiz ama meşru: kartın geçmişinde benzeri olan büyük alışveriş
        for (int i = 0; i < 20; i++)
        {
            var c = RandomCard();
            var big = Scale(c, 5, 8);
            // Geçmiş büyük alışveriş ilk yarıda (normal, belirsiz değil); benzeri ikinci yarıda gelir
            Add(c, big, "TR", "Electronics", RandomTime(30, 60, 10, 20), GroundTruth.Legit);
            Add(c, Math.Round(big * (decimal)(0.9 + rnd.NextDouble() * 0.2), 2), "TR", "Electronics",
                RandomTime(0, 30, 10, 20), GroundTruth.Legit, true);
        }

        // 4b) Belirsiz sinsi sahtecilik: orta riskli ülke, gece, tek seferlik orta-yüksek tutar
        for (int i = 0; i < 50; i++)
        {
            var c = RandomCard();
            Add(c, Scale(c, 3, 5), Pick(MediumRisk), Pick(AllCategories), RandomTime(0, 30, 0, 5),
                GroundTruth.Fraud, true);
        }

        // Zamana göre sırala (eşitlikte üretim sırası korunur), sonra Id ver
        var sorted = list.OrderBy(t => t.Timestamp).ToList();
        for (int i = 0; i < sorted.Count; i++) sorted[i].Id = $"T{i + 1:D4}";
        return sorted;
    }
}
