// Önbellekteki sonuçlardan metrikleri hesaplar ve docs/evaluation.md dosyasına Markdown tablolar olarak yazar.
// Uncertain kararlar doğruluğa SAYILMAZ; ayrıca (yükseltme oranı olarak) raporlanır.

public static class EvalMetrics
{
    record Stats(int N, int Errors, int Decided, int Correct, int Tp, int Fp, int Fn, int Uncertain, double AvgTools, double AvgRequests);

    static string Pct(int a, int b) => b == 0 ? "n/a" : $"{100.0 * a / b:F1}% ({a}/{b})";

    // Hatalı kayıtlar hesaba katılmaz, sadece sayılır
    static Stats Compute(List<EvalRecord> recs)
    {
        var ok = recs.Where(r => r.Error is null).ToList();
        var decided = ok.Where(r => r.Verdict != "Uncertain").ToList();
        int Count(string verdict, GroundTruth truth) => decided.Count(r => r.Verdict == verdict && r.GroundTruth == truth);
        int tp = Count("Reject", GroundTruth.Fraud), fp = Count("Reject", GroundTruth.Legit);
        int fn = Count("Approve", GroundTruth.Fraud), tn = Count("Approve", GroundTruth.Legit);
        return new Stats(recs.Count, recs.Count - ok.Count, decided.Count, tp + tn, tp, fp, fn,
                         ok.Count - decided.Count,
                         ok.Count == 0 ? 0 : ok.Average(r => r.ToolCalls), ok.Count == 0 ? 0 : ok.Average(r => r.Requests));
    }

    static string Table(string[] header, IEnumerable<string[]> rows) =>
        "| " + string.Join(" | ", header) + " |\n|" + string.Concat(header.Select(_ => "---|")) + "\n" +
        string.Concat(rows.Select(r => "| " + string.Join(" | ", r) + " |\n"));

    // Ajan, Baseline A (hepsini Reject) ve Baseline B (hepsini insana yolla) karşılaştırması
    static string Comparison(List<EvalRecord> recs)
    {
        var s = Compute(recs);
        var ok = recs.Where(r => r.Error is null).ToList();
        int fraud = ok.Count(r => r.GroundTruth == GroundTruth.Fraud);
        return Table(new[] { "Strateji", "Doğruluk", "Precision (Fraud)", "Recall (Fraud)", "İnsana yükseltme" }, new[]
        {
            new[] { "Ajan (Uncertain hariç)", Pct(s.Correct, s.Decided), Pct(s.Tp, s.Tp + s.Fp), Pct(s.Tp, s.Tp + s.Fn), Pct(s.Uncertain, ok.Count) },
            new[] { "Baseline A: hepsini Reject", Pct(fraud, ok.Count), Pct(fraud, ok.Count), Pct(fraud, fraud), "0%" },
            new[] { "Baseline B: hepsini insana yolla", "n/a", "n/a", "n/a", Pct(ok.Count, ok.Count) },
        });
    }

    public static void WriteReport(List<Transaction> all)
    {
        var main = EvalRunner.Load(EvalRunner.MainPath);
        var failure = EvalRunner.Load(EvalRunner.FailurePath);
        var amb = main.Where(r => r.IsAmbiguous).ToList();
        var engine = new RuleEngine(all);
        var sb = new System.Text.StringBuilder();

        sb.AppendLine("# Değerlendirme Raporu\n");
        sb.AppendLine("## Yöntem\n");
        sb.AppendLine("Kural motorunun \"Review\" dediği işlemler ajana verilir (GroundTruth ve IsAmbiguous ajana gönderilmez; sadece skorlamada kullanılır). " +
                      "Doğruluk, precision ve recall yalnızca kesin karar verilen (Approve/Reject) vakalar üzerinden hesaplanır; Reject = Fraud tahmini, Approve = Legit tahmini. " +
                      "Uncertain (insana yükseltme) doğruluğa sayılmaz, ayrıca raporlanır. API hatası alan vakalar metriklerin dışında tutulur ve hata sayısı olarak gösterilir. " +
                      "Not: İlk çalıştırma (run 1) yanlışlıkla eşzamanlı süreçlerle bozuldu (vakalar iki kez sorgulandı, istek sayıları şişti). Bu yüzden nihai sonuçlar tek süreçli temiz çalıştırmadandır; run 1 (data/eval_results_run1_concurrent.json) yalnızca karar kararlılığı karşılaştırması için tutuldu.\n");

        sb.AppendLine("## Ana sonuçlar\n");
        sb.AppendLine(Table(new[] { "Küme", "Vaka", "Hata", "Doğruluk", "Precision (Fraud)", "Recall (Fraud)", "Uncertain oranı", "Ort. araç çağrısı", "Ort. istek" },
            new[] { ("Tüm Review", main), ("Sadece Ambiguous", amb) }.Select(x =>
            {
                var s = Compute(x.Item2);
                int valid = s.N - s.Errors;
                return new[] { x.Item1, s.N.ToString(), s.Errors.ToString(), Pct(s.Correct, s.Decided), Pct(s.Tp, s.Tp + s.Fp),
                               Pct(s.Tp, s.Tp + s.Fn), Pct(s.Uncertain, valid), $"{s.AvgTools:F2}", $"{s.AvgRequests:F2}" };
            })));
        sb.AppendLine($"Toplam istek (vaka başına ayrı ölçüldü): {main.Sum(r => r.Requests)}\n");

        sb.AppendLine("## Baseline karşılaştırması (tüm Review vakaları)\n");
        sb.AppendLine(Comparison(main));
        sb.AppendLine("## Ambiguous alt kümesi\n");
        sb.AppendLine(Comparison(amb));

        // Karar kararlılığı: temiz çalıştırma ile run 1 karşılaştırması
        var run1Path = Path.Combine(Settings.FindRoot(), "data", "eval_results_run1_concurrent.json");
        if (File.Exists(run1Path))
        {
            var run1 = EvalRunner.Load(run1Path).ToDictionary(r => r.TransactionId);
            var changed = main.Where(r => run1.TryGetValue(r.TransactionId, out var o) && o.Verdict != r.Verdict).ToList();
            sb.AppendLine("## Karar kararlılığı (run 1 ile karşılaştırma)\n");
            sb.AppendLine($"Aynı vakalarda iki çalıştırmanın kararı {Pct(main.Count - changed.Count, main.Count)} uyuştu (sıcaklık 0 olsa da model tam deterministik değildir).\n");
            sb.AppendLine(Table(new[] { "Vaka", "Run 1", "Temiz çalıştırma", "Gerçek" },
                changed.Select(r => new[] { r.TransactionId, run1[r.TransactionId].Verdict, r.Verdict, r.GroundTruth.ToString() })));
        }

        // Uçtan uca: Approve/Reject kural motorundan, Review ise ajan kararından
        sb.AppendLine("## Uçtan uca (tüm işlemler)\n");
        var byId = main.Where(r => r.Error is null).ToDictionary(r => r.TransactionId);
        var final = all.Select(t =>
        {
            var d = engine.Evaluate(t).Decision;
            string v = d != Decision.Review ? d.ToString() : byId.TryGetValue(t.Id, out var r) ? r.Verdict : "Missing";
            return (t.GroundTruth, Verdict: v);
        }).ToList();
        var cols = new[] { "Approve", "Reject", "Uncertain", "Missing" }.Where(c => c != "Missing" || final.Any(f => f.Verdict == "Missing")).ToArray();
        sb.AppendLine(Table(new[] { "Gerçek \\ Karar" }.Concat(cols).ToArray(),
            new[] { GroundTruth.Fraud, GroundTruth.Legit }.Select(g =>
                new[] { g.ToString() }.Concat(cols.Select(c => final.Count(f => f.GroundTruth == g && f.Verdict == c).ToString())).ToArray())));
        int e2eCorrect = final.Count(f => (f.Verdict == "Reject" && f.GroundTruth == GroundTruth.Fraud) || (f.Verdict == "Approve" && f.GroundTruth == GroundTruth.Legit));
        int e2eDecided = final.Count(f => f.Verdict is "Approve" or "Reject");
        sb.AppendLine($"- Approve'a kaçan Fraud: **{final.Count(f => f.GroundTruth == GroundTruth.Fraud && f.Verdict == "Approve")}**");
        sb.AppendLine($"- Kesin karar verilenler üzerinden doğruluk: {Pct(e2eCorrect, e2eDecided)}");
        sb.AppendLine($"- İnsana yükseltilen (Uncertain): {Pct(final.Count(f => f.Verdict == "Uncertain"), final.Count)}\n");

        sb.AppendLine("## Araç arızası testi\n");
        if (failure.Count == 0) sb.AppendLine("Henüz çalıştırılmadı.\n");
        else
        {
            // Çökme: exception ajanın dışına sızdı. Düşüş: ajan arızayı yakalayıp Uncertain'a döndü (Error alanı dolu olsa bile).
            var crashed = failure.Count(r => r.Error?.StartsWith("Crash") == true);
            var fellBack = failure.Count(r => r.Error?.StartsWith("Crash") != true && r.Verdict == "Uncertain");
            var sure = failure.Where(r => r.Error is null && r.Verdict != "Uncertain").ToList();
            sb.AppendLine("Sabit seed (42) ile seçilen Review vakalarında üç araç da her çağrıda \"Error: service unavailable\" exception'ı fırlatır.\n");
            sb.AppendLine(Table(new[] { "Vaka", "Çökme", "Uncertain'a düştü", "Yine de kesin karar", "Kesin kararlardan doğru" },
                new[] { new[] { failure.Count.ToString(), crashed.ToString(), fellBack.ToString(), sure.Count.ToString(),
                                Pct(sure.Count(r => (r.Verdict == "Reject") == (r.GroundTruth == GroundTruth.Fraud)), sure.Count) } }));
            sb.AppendLine("Not: Araç hatası art arda tekrarlanınca exception döngüden çıkıyor (büyük olasılıkla Microsoft.Extensions.AI’ın ardışık hata sınırı; doğrulanmadı); ajan bunu yakalar ve Uncertain döner, kayıtta Error alanı \"API error\" olarak görünür.\n");
        }

        sb.AppendLine("## Sınırlamalar\n");
        sb.AppendLine("- Veri sentetiktir; gerçek işlem dağılımını yansıtmaz.");
        sb.AppendLine("- Kural motorundan Approve'a kaçan Fraud yoktur (kuralların kapsamı sınırlı olduğu için bu veri setinde her Fraud en az bir kural tetikliyor); bu nedenle ajanın kural motorunun kaçırdığı sahteciliği yakalama yeteneği ölçülmemiştir.");
        sb.AppendLine("- Ülke risk tablosu uydurmadır, gerçek bir risk değerlendirmesi değildir.");
        sb.AppendLine("- Uncertain oranı yüksektir ve ajanın sahtecilik recall'ü Baseline A'nın (hepsini Reject: %100) altındadır; bu sonuç dürüstçe raporlanır. Doğruluk yalnızca kesin karar verilen vakalar üzerinden hesaplandığı için Uncertain'lar bu rakama yansımaz.");
        sb.AppendLine("- Tek model denendi; sonuçlar başka modeller için genellenemez.");
        sb.AppendLine($"- Örneklem küçüktür ({EvalRunner.ReviewCases(all).Count} Review vakası); yüzdeler geniş güven aralıklarına sahiptir.");

        var md = sb.ToString();
        File.WriteAllText(Path.Combine(Settings.FindRoot(), "docs", "evaluation.md"), md);
        Console.WriteLine(md);
    }
}
