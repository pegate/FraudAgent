# Değerlendirme Raporu

## Yöntem

Kural motorunun "Review" dediği işlemler ajana verilir (GroundTruth ve IsAmbiguous ajana gönderilmez; sadece skorlamada kullanılır). Doğruluk, precision ve recall yalnızca kesin karar verilen (Approve/Reject) vakalar üzerinden hesaplanır; Reject = Fraud tahmini, Approve = Legit tahmini. Uncertain (insana yükseltme) doğruluğa sayılmaz, ayrıca raporlanır. API hatası alan vakalar metriklerin dışında tutulur ve hata sayısı olarak gösterilir. Not: İlk çalıştırma (run 1) yanlışlıkla eşzamanlı süreçlerle bozuldu (vakalar iki kez sorgulandı, istek sayıları şişti). Bu yüzden nihai sonuçlar tek süreçli temiz çalıştırmadandır; run 1 (data/eval_results_run1_concurrent.json) yalnızca karar kararlılığı karşılaştırması için tutuldu.

## Ana sonuçlar

| Küme | Vaka | Hata | Doğruluk | Precision (Fraud) | Recall (Fraud) | Uncertain oranı | Ort. araç çağrısı | Ort. istek |
|---|---|---|---|---|---|---|---|---|
| Tüm Review | 104 | 0 | 70,1% (47/67) | 75,9% (22/29) | 62,9% (22/35) | 35,6% (37/104) | 3,12 | 2,04 |
| Sadece Ambiguous | 73 | 0 | 79,5% (35/44) | 100,0% (14/14) | 60,9% (14/23) | 39,7% (29/73) | 3,16 | 2,05 |

Toplam istek (vaka başına ayrı ölçüldü): 212

## Baseline karşılaştırması (tüm Review vakaları)

| Strateji | Doğruluk | Precision (Fraud) | Recall (Fraud) | İnsana yükseltme |
|---|---|---|---|---|
| Ajan (Uncertain hariç) | 70,1% (47/67) | 75,9% (22/29) | 62,9% (22/35) | 35,6% (37/104) |
| Baseline A: hepsini Reject | 60,6% (63/104) | 60,6% (63/104) | 100,0% (63/63) | 0% |
| Baseline B: hepsini insana yolla | n/a | n/a | n/a | 100,0% (104/104) |

## Ambiguous alt kümesi

| Strateji | Doğruluk | Precision (Fraud) | Recall (Fraud) | İnsana yükseltme |
|---|---|---|---|---|
| Ajan (Uncertain hariç) | 79,5% (35/44) | 100,0% (14/14) | 60,9% (14/23) | 39,7% (29/73) |
| Baseline A: hepsini Reject | 68,5% (50/73) | 68,5% (50/73) | 100,0% (50/50) | 0% |
| Baseline B: hepsini insana yolla | n/a | n/a | n/a | 100,0% (73/73) |

## Karar kararlılığı (run 1 ile karşılaştırma)

Aynı vakalarda iki çalıştırmanın kararı 93,3% (97/104) uyuştu (sıcaklık 0 olsa da model tam deterministik değildir).

| Vaka | Run 1 | Temiz çalıştırma | Gerçek |
|---|---|---|---|
| T0018 | Reject | Uncertain | Legit |
| T0111 | Uncertain | Reject | Legit |
| T0266 | Uncertain | Approve | Fraud |
| T0297 | Approve | Uncertain | Fraud |
| T0365 | Approve | Reject | Fraud |
| T0369 | Reject | Uncertain | Fraud |
| T0378 | Uncertain | Reject | Fraud |

## Uçtan uca (tüm işlemler)

| Gerçek \ Karar | Approve | Reject | Uncertain |
|---|---|---|---|
| Fraud | 13 | 68 | 28 |
| Legit | 269 | 7 | 9 |

- Approve'a kaçan Fraud: **13**
- Kesin karar verilenler üzerinden doğruluk: 94,4% (337/357)
- İnsana yükseltilen (Uncertain): 9,4% (37/394)

## Araç arızası testi

Sabit seed (42) ile seçilen Review vakalarında üç araç da her çağrıda "Error: service unavailable" exception'ı fırlatır.

| Vaka | Çökme | Uncertain'a düştü | Yine de kesin karar | Kesin kararlardan doğru |
|---|---|---|---|---|
| 10 | 0 | 10 | 0 | n/a |

Not: Araç hatası art arda tekrarlanınca exception döngüden çıkıyor (büyük olasılıkla Microsoft.Extensions.AI’ın ardışık hata sınırı; doğrulanmadı); ajan bunu yakalar ve Uncertain döner, kayıtta Error alanı "API error" olarak görünür.

## Sınırlamalar

- Veri sentetiktir; gerçek işlem dağılımını yansıtmaz.
- Kural motorundan Approve'a kaçan Fraud yoktur (kuralların kapsamı sınırlı olduğu için bu veri setinde her Fraud en az bir kural tetikliyor); bu nedenle ajanın kural motorunun kaçırdığı sahteciliği yakalama yeteneği ölçülmemiştir.
- Ülke risk tablosu uydurmadır, gerçek bir risk değerlendirmesi değildir.
- Uncertain oranı yüksektir ve ajanın sahtecilik recall'ü Baseline A'nın (hepsini Reject: %100) altındadır; bu sonuç dürüstçe raporlanır. Doğruluk yalnızca kesin karar verilen vakalar üzerinden hesaplandığı için Uncertain'lar bu rakama yansımaz.
- Tek model denendi; sonuçlar başka modeller için genellenemez.
- Örneklem küçüktür (104 Review vakası); yüzdeler geniş güven aralıklarına sahiptir.
