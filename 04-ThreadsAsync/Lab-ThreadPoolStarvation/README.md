# Lab: Threadpool starvation

`.Result` / `.Wait()` ile async kodu bloklayarak beklemenin (sync-over-async), yoğun trafikte
ASP.NET Core uygulamasını nasıl kilitlediğini ölçen küçük bir deney.

## Deney

İki endpoint **aynı işi** yapar: "dış kargo API'sinin" 1 saniyede cevap vermesini bekler. Tek fark bekleme şekli:

| Endpoint | Bekleme | Beklerken thread |
|----------|---------|------------------|
| `/tracking/async` | `await CallCarrierApiAsync()` | Havuza döner, başka isteğe hizmet eder |
| `/tracking/blocking` | `CallCarrierApiAsync().Wait()` | 1 saniye boyunca bloklanır |

- `StarvationApi`: İki endpoint + havuzu her 250 ms'de bir ölçen sayaç (`ThreadPool.ThreadCount`, `ThreadPool.PendingWorkItemCount`). Ölçüm, havuz aç kaldığında kendisi de aç kalmasın diye havuz dışındaki ayrı bir thread'de yapılır.
- `LoadTester`: N sanal kullanıcı, belirli bir süre boyunca durmadan istek atar; istek/saniye, medyan ve p95 süre, zaman aşımı sayısı ile havuzun zaman çizelgesini yazdırır. Ek araç (k6, dotnet-counters) gerekmez.

## Çalıştırma

İki terminal aç. Repo kökünden:

```bash
# 1. terminal: API (Release modda)
dotnet run -c Release --project 04-ThreadsAsync/Lab-ThreadPoolStarvation/StarvationApi -- --urls http://localhost:5000

# 2. terminal: yük testi  (endpoint, kullanıcı sayısı, saniye)
dotnet run -c Release --project 04-ThreadsAsync/Lab-ThreadPoolStarvation/LoadTester -- /tracking/async 200 30
dotnet run -c Release --project 04-ThreadsAsync/Lab-ThreadPoolStarvation/LoadTester -- /tracking/blocking 200 30
```

**Her testten önce API'yi yeniden başlat;** önceki test havuzu büyütmüş olabilir.

"Yama" deneyi: API'yi havuz baştan 300 thread ile başlayacak şekilde çalıştırıp `/tracking/blocking`'i tekrar test et:

```bash
dotnet run -c Release --project 04-ThreadsAsync/Lab-ThreadPoolStarvation/StarvationApi -- --urls http://localhost:5000 --min-threads 300
```

## Sonuçlar

Örnek ölçüm: 2 çekirdekli bir Linux makinede, 200 eşzamanlı kullanıcı, 30 saniye. (Kendi makinende rakamlar değişir; aşağıdaki tabloya kendi sonuçlarını ekle.)

| Senaryo | İstek/sn | Medyan | p95 | Zaman aşımı | En yüksek thread | En uzun kuyruk |
|---------|---------:|-------:|----:|------------:|-----------------:|---------------:|
| `/tracking/async` | 199 | 1003 ms | 1017 ms | 0 | 14 | 19 |
| `/tracking/blocking` | **0** | — | — | **600** | 133 | 372 |
| Windows makinem: `/tracking/async` | 198,7 | 1005 ms | 1013 ms | 0 | 19 | 14 |
| Windows makinem: `/tracking/blocking` | **22,1** | **4014 ms** | **7057 ms** | **309** | 73 | 176 |

`/tracking/blocking` zaman çizelgesinden bir kesit:

```
  0s  thread:   10  kuyruk:    191
  5s  thread:   34  kuyruk:    164
 10s  thread:   54  kuyruk:    133
 20s  thread:   93  kuyruk:    368
 30s  thread:  133  kuyruk:    310
```

## Ne oldu?

- **async:** 200 kullanıcı, her istek 1 sn → saniyede ~200 istek. Bekleme sırasında hiçbir thread tutulmadığı için 14 thread yetti.
- **blocking:** Havuz çekirdek sayısı kadar (2) thread ile başladı. Her thread bir isteği 1 saniye bloklayarak beklediği için yeni istekler kuyrukta birikti. .NET havuza saniyede yaklaşık 4 thread ekledi, ama kuyruk ondan hızlı büyüdü; istekler 10 saniyelik zaman aşımına düştü ve **30 saniyede tek bir istek bile başarıyla tamamlanmadı.** Uygulama ayakta, ama cevap veremiyor: **thread pool starvation.**
- **min-threads "yaması":** Havuzu baştan büyütmek blocking endpoint'i kurtarıyor gibi görünebilir, ama yüzlerce thread bellek ve context switch maliyeti demek; yük o sayıyı aşınca aynı sorun geri gelir. Asıl çözüm thread eklemek değil, **beklerken thread tutmamak** (`await`, async all the way).
