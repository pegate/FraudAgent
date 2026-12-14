# FraudAgent

FraudAgent, kural motorunun "Review" olarak işaretlediği şüpheli kart işlemlerini inceleyen küçük bir .NET konsol uygulamasıdır.
Bir LLM, tool-calling ile işlem verilerini (müşteri geçmişi, cihaz, konum vb.) sorgulayarak işlemin onaylanması veya reddedilmesi için gerekçeli bir karar önerir.
Proje bir okul projesi olarak, sade ve okunaklı tutulmuştur. Şu an yalnızca iskelet hazırdır.

## Klasör yapısı

```
README.md        Proje açıklaması
docs/            Dokümantasyon
data/            Örnek işlem ve müşteri verileri
src/
  FraudAgent.csproj   Proje dosyası (.NET 10, paket yok)
  Program.cs          Konsol menüsü (giriş noktası)
  Models/             Veri sınıfları (işlem, ülke riski vb.)
  Data/               Sentetik veri üretici ve JSON kaydet/yükle
  Rules/              Kural motoru (Allow / Review / Block)
  Tools/              LLM'in çağırabileceği araçlar
  Agent/              LLM ile tool-calling döngüsü
  Evaluation/         Agent'ın doğruluğunu ölçen değerlendirme
```

## Çalıştırma

Gereksinim: .NET 10 SDK

```
dotnet run --project src
```

## Kural motoru

`RuleEngine` her işleme üç kural uygular (eşikler `src/Rules/RuleEngine.cs` başındaki sabitlerdir):

- **Ülke:** yüksek riskli ülke `HighRiskCountry`, orta riskli ülke `MediumRiskCountry` tetikler.
- **Tutar:** tutar `HighAmountThreshold` değerini aşarsa `HighAmount` tetiklenir.
- **Burst:** aynı kartın son `BurstWindowMinutes` dakikada `BurstCount` veya daha fazla işlemi varsa `Burst` tetiklenir.

Karar politikası: hiç kural tetiklenmediyse **Approve**; `HighRiskCountry` ile birlikte `HighAmount` veya `Burst` tetiklendiyse **Reject**; diğer durumlarda **Review**.

## Tools

`FraudTools` agent'ın çağıracağı üç salt-okunur araç sunar: `GetCardHistory` (kartın son işlemleri), `GetCardStatistics` (kart özeti) ve `GetCountryRisk` (ülke riski ve kartın o ülkeyi daha önce kullanıp kullanmadığı).
Araçlar yalnızca aynı kartın incelenen işlemden **önceki** işlemlerini görür; `GroundTruth` ve `IsAmbiguous` etiketleri hiçbir çıktıda yer almaz. Hatalı girdilerde exception yerine `Error` alanı döner.
