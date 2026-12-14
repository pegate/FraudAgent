# Değerlendirme Raporu

## Yöntem

Kural motorunun "Review" dediği işlemler ajana verilir (GroundTruth ve IsAmbiguous ajana gönderilmez; sadece skorlamada kullanılır). Doğruluk, precision ve recall yalnızca kesin karar verilen (Approve/Reject) vakalar üzerinden hesaplanır; Reject = Fraud tahmini, Approve = Legit tahmini. Uncertain (insana yükseltme) doğruluğa sayılmaz, ayrıca raporlanır. API hatası alan vakalar metriklerin dışında tutulur ve hata sayısı olarak gösterilir.

## Ana sonuçlar

| Küme | Vaka | Hata | Doğruluk | Precision (Fraud) | Recall (Fraud) | Uncertain oranı | Ort. araç çağrısı | Ort. istek* |
|---|---|---|---|---|---|---|---|---|
| Tüm Review | 104 | 0 | 68,7% (46/67) | 75,0% (21/28) | 60,0% (21/35) | 35,6% (37/104) | 3,12 | 3,87 |
| Sadece Ambiguous | 73 | 0 | 79,1% (34/43) | 100,0% (13/13) | 59,1% (13/22) | 41,1% (30/73) | 3,18 | 4,07 |

\* İstek sayıları şişmiştir (bkz. Sınırlamalar); tek süreçle ölçülen temiz vakalarda ortalama yaklaşık 2 istektir (araç turu + cevap turu).

## Baseline karşılaştırması (tüm Review vakaları)

| Strateji | Doğruluk | Precision (Fraud) | Recall (Fraud) | İnsana yükseltme |
|---|---|---|---|---|
| Ajan (Uncertain hariç) | 68,7% (46/67) | 75,0% (21/28) | 60,0% (21/35) | 35,6% (37/104) |
| Baseline A: hepsini Reject | 60,6% (63/104) | 60,6% (63/104) | 100,0% (63/63) | 0% |
| Baseline B: hepsini insana yolla | n/a | n/a | n/a | 100,0% (104/104) |

## Ambiguous alt kümesi

| Strateji | Doğruluk | Precision (Fraud) | Recall (Fraud) | İnsana yükseltme |
|---|---|---|---|---|
| Ajan (Uncertain hariç) | 79,1% (34/43) | 100,0% (13/13) | 59,1% (13/22) | 41,1% (30/73) |
| Baseline A: hepsini Reject | 68,5% (50/73) | 68,5% (50/73) | 100,0% (50/50) | 0% |
| Baseline B: hepsini insana yolla | n/a | n/a | n/a | 100,0% (73/73) |

## Uçtan uca (tüm işlemler)

| Gerçek \ Karar | Approve | Reject | Uncertain |
|---|---|---|---|
| Fraud | 14 | 67 | 28 |
| Legit | 269 | 7 | 9 |

- Approve'a kaçan Fraud: **14**
- Kesin karar verilenler üzerinden doğruluk: 94,1% (336/357)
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
- Ana değerlendirme sırasında bir işletim hatası yüzünden iki değerlendirme süreci kısa süre eşzamanlı çalıştı: 94 vaka iki kez sorgulandı, paylaşılan sayaç yüzünden vaka başına istek sayıları şişti ve cache'te her vaka için son yazılan kayıt kaldı. Bu 94 vakanın 6'sında iki çalıştırmanın kararı farklıydı (hepsi kesin karar ile Uncertain arasında), yani sıcaklık 0 olsa da model tamamen deterministik değildir.
- Tek model denendi; sonuçlar başka modeller için genellenemez.
- Örneklem küçüktür (104 Review vakası); yüzdeler geniş güven aralıklarına sahiptir.
