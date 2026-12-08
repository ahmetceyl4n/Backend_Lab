# Lab: N+1 problemi

Aynı ekranı dört farklı EF Core sorgusuyla doldurup **veritabanına kaç SQL gittiğini** ve **ne kadar sürdüğünü** ölçen küçük bir deney.

## Senaryo

"Son 50 sipariş" ekranı. Her satırda sipariş no, **müşteri adı**, **kalem sayısı** ve tutar var.
Veri: 50 müşteri, 200 sipariş, her siparişte 1–5 kalem.

| # | Yöntem | Ne oluyor? |
|---|--------|-----------|
| 1 | Lazy loading (N+1) | Siparişler tek sorguda gelir; `o.Customer.Name` ve `o.Lines.Count`'a dokunulunca her sipariş için ayrı sorgular gider |
| 2 | `ToList()` önce | Bütün tablo belleğe çekilir, sıralama/Take bellekte yapılır, sonra yine N+1 |
| 3 | `Include` | Müşteri ve kalemler JOIN ile aynı sorguda gelir; ama bütün kolonlar ve bütün kalem satırları taşınır |
| 4 | `Select` ile projeksiyon | Sadece ekrandaki kolonlar; kalem sayısını veritabanı `COUNT` ile hesaplar |

Ölçüm: `QueryCounter`, EF Core'a takılan bir `DbCommandInterceptor`. Giden her SQL komutunu sayar, istenirse SQL'i ekrana basar ve her komuta yapay ağ gecikmesi ekler.

## Çalıştırma

Repo kökünden:

```bash
# 1. PostgreSQL'i başlat (port 5434)
docker compose -f 05-EfCore/Lab-NPlusOne/docker-compose.yml up -d

# 2. Lab'i çalıştır (ilk çalıştırmada tabloları ve örnek veriyi oluşturur)
dotnet run -c Release --project 05-EfCore/Lab-NPlusOne/NPlusOne

# Gerçekçi ağ gecikmesiyle (veritabanı ayrı sunucudaymış gibi, sorgu başına 2 ms)
dotnet run -c Release --project 05-EfCore/Lab-NPlusOne/NPlusOne -- --gecikme 2

# Gönderilen SQL'leri görmek için
dotnet run -c Release --project 05-EfCore/Lab-NPlusOne/NPlusOne -- --sql

# İş bitince
docker compose -f 05-EfCore/Lab-NPlusOne/docker-compose.yml down
```

**Neden `--gecikme`?** Bilgisayarındaki Docker'da çalışan PostgreSQL'e bir sorgu milisaniyenin altında gider gelir; N+1'in maliyeti olduğundan küçük görünür. Gerçek projelerde veritabanı ayrı bir sunucudadır ve her sorgu bir ağ turu demektir (genelde 1–5 ms). Asıl maliyet sorgu **sayısından** gelir.

## Sonuçlar

| Yöntem | SQL sorgusu | Ort. süre | Ort. süre (`--gecikme 2`) |
|--------|------------:|----------:|--------------------------:|
| 1. Lazy loading (N+1) | | | |
| 2. ToList önce | | | |
| 3. Include | | | |
| 4. Select | | | |

## Ne öğrendim?

*(Sonuçlara bakıp kendi cümlelerinle 3-4 madde yaz.)*
