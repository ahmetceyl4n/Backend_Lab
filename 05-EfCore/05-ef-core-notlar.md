# 5. Entity Framework Core: Notlar

Bu dosya 5. konunun birleşik notudur: her parçanın anlatımı, örnekler, kod, 💡 mülakat notları ve alıştırmalar (cevaplar gizli; önce kendin cevapla, sonra aç).

**İçindekiler**

1. EF Core ne yapar: ORM, Entity, DbSet, DbContext, LINQ'in SQL'e çevrilmesi
2. Change tracking ve `AsNoTracking`
3. İlişkili verileri yüklemek: eager / explicit / lazy ve N+1
4. Projeksiyon (`Select`), kartezyen patlama ve `AsSplitQuery` (+ `Select` ile `SelectMany` farkı)
5. Migration (+ "snapshot" ne demek)
6. `SaveChanges` ve transaction (+ DDD'de neden navigation yerine Id)
7. Concurrency: optimistic, pessimistic, atomik güncelleme ve DbContext'in ömrü
8. Toplu işlemler, raw SQL ve performans kontrol listesi
- Lab: N+1 (`Lab-NPlusOne/`)
- Tekrar için tek sayfalık özet (en sonda)

---

## 1. parça: EF Core ne yapar?

### ORM nedir?

Veritabanı **tablolar ve satırlar** ile, C# ise **sınıflar ve nesneler** ile çalışır. Arada sürekli çeviri yapmak gerekir: SQL yaz, sonucu oku, her sütunu nesnenin ilgili alanına koy. **ORM (Object-Relational Mapper)** bu çeviriyi senin yerine yapan araçtır; EF Core, .NET'in ORM'idir.

Günlük hayattan: Yabancı bir ülkede tercüman. Sen Türkçe konuşuyorsun (C# ve LINQ), karşı taraf başka bir dil (SQL). Tercüman (EF Core) ikisinin arasında çeviriyor.

### Üç temel parça

```csharp
// 1. Entity: bir tabloya karşılık gelen sınıf. Bir nesne = bir satır.
public class Siparis
{
    public int Id { get; set; }                  // Primary key (adı Id olduğu için EF Core anlıyor)
    public string MusteriAdi { get; set; } = "";
    public decimal Tutar { get; set; }
    public DateTime Tarih { get; set; }
}

// 2. DbContext: veritabanıyla konuşan oturum
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Siparis> Siparisler => Set<Siparis>();   // 3. DbSet: bir tablo
}

// Program.cs: Scoped olarak kaydedilir
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
```

- **Entity:** Tablonun C#'taki karşılığı.
- **DbSet:** Tablonun kendisi, sorguların başladığı yer. "DbSet zaten bir repository."
- **DbContext:** Bir **oturum.** Bağlantıyı yönetir, sorguları çalıştırır, okunan nesneleri takip eder ve değişiklikleri tek seferde kaydeder. "DbContext zaten bir Unit of Work."

`AddDbContext` DbContext'i **Scoped** kaydeder: istek başına bir tane. Sebepleri: DbContext thread-safe değildir (aynı anda iki istek kullanmamalı), ve change tracker istek bitince temizlenmelidir (yoksa takip edilen nesneler birikir, bellek şişer ve bayat veri görülür).

### LINQ'in SQL'e çevrilmesi

```csharp
var buyukSiparisler = await db.Siparisler
    .Where(s => s.Tutar > 1000)
    .OrderByDescending(s => s.Tarih)
    .Take(10)
    .ToListAsync();
```

```sql
SELECT s."Id", s."MusteriAdi", s."Tutar", s."Tarih"
FROM "Siparisler" AS s
WHERE s."Tutar" > 1000
ORDER BY s."Tarih" DESC
LIMIT 10
```

Arka planda:

1. `Where`, `OrderBy`, `Take` çalıştırılmaz; bir **sorgu tarifi** (expression tree) biriktirilir. `IQueryable` bu.
2. `ToListAsync()` gelince EF Core tarifi seçtiğin veritabanının diline (PostgreSQL, SQL Server...) çevirir.
3. SQL veritabanına gönderilir, sonuç satırları gelir.
4. Her satır bir nesneye dönüştürülür (**materialization**).

Üretilen SQL'i görmek için `.ToQueryString()` ya da loglar. **EF Core ile çalışırken ürettiği SQL'e bakmak en önemli alışkanlık.**

```csharp
var sorgu = db.Siparisler.Where(s => s.Tutar > 1000);   // henüz çalışmadı, sadece tarif
Console.WriteLine(sorgu.ToQueryString());                // üreteceği SQL
var liste = await sorgu.ToListAsync();                   // SQL şimdi gider
```

### Filtre `ToList`'ten önce mi, sonra mı?

```csharp
// A: filtre SQL'e gider, sadece Tutar > 1000 olanlar gelir
var a = await db.Siparisler.Where(s => s.Tutar > 1000).ToListAsync();

// B: BÜTÜN tablo gelir, filtre bellekte yapılır
var b = (await db.Siparisler.ToListAsync()).Where(s => s.Tutar > 1000).ToList();
```

A'nın SQL'inde `WHERE` var, B'ninkinde yok. B'de milyonlarca satır ağdan geçer ve belleğe dolar. Kural: **`ToList()` sorgunun bittiği noktadır; öncesi SQL'e gider, sonrası bellekte çalışır.**

### Çeviremediği şeyler

```csharp
var liste = await db.Siparisler
    .Where(s => BenimOzelHesabim(s.Tutar) > 100)     // ❌ kendi C# metodun
    .ToListAsync();
```

Veritabanı senin C# metodunu bilmez; EF Core "could not be translated" hatası verir. Eski EF sürümleri böyle durumlarda bütün tabloyu sessizce belleğe çekerdi; EF Core 3'ten beri açıkça hata veriyor. Çözüm: Mantığı SQL'e çevrilebilir şekilde yazmak ya da gerçekten bellekte yapılması gerekiyorsa önce bilerek çekmek.

### 💡 Mülakat notu: EF Core temelleri

EF Core bir ORM'dir: LINQ sorgularını SQL'e çevirir ve sonuç satırlarını nesnelere dönüştürür. Entity bir tabloyu, DbSet tabloya erişimi (repository), DbContext ise bir oturumu (unit of work) temsil eder. `IQueryable` bir sorgu tarifidir; `ToListAsync` gibi bir çağrıyla SQL'e çevrilip çalıştırılır, sonrası bellekte çalışır. DbContext Scoped'dır, çünkü thread-safe değildir ve change tracker istek başına temizlenmelidir.

## 2. parça: Change tracking ve AsNoTracking

### Change tracking

DbContext, veritabanından çektiği her entity'nin bir kopyasını (**snapshot**) aklında tutar. `SaveChanges` çağrılınca nesnenin şimdiki halini bu kopyayla karşılaştırır ve **sadece değişen kolonlar** için UPDATE yazar. Ayrıca `Update` çağırmana gerek yoktur.

Garson gibi düşün: Masaya ne getirdiğini aklında tutar, sen kalkınca neyin eksildiğine bakıp hesabı ona göre çıkarır.

```csharp
var siparis = await db.Siparisler.FirstAsync(s => s.Id == 5);   // takibe alındı: Unchanged
siparis.Tutar = 1500;                                           // durum: Modified
await db.SaveChangesAsync();
// UPDATE "Siparisler" SET "Tutar" = 1500 WHERE "Id" = 5
```

Bir entity'nin durumları:

| Durum | Anlamı | SaveChanges'ta |
| --- | --- | --- |
| `Added` | Yeni eklendi | INSERT |
| `Unchanged` | Okundu, değişmedi | Hiçbir şey |
| `Modified` | Değişti | UPDATE |
| `Deleted` | Silinmek üzere işaretlendi | DELETE |
| `Detached` | DbContext onu takip etmiyor (*detached* = ayrılmış, kopmuş) | Hiçbir şey |

### AsNoTracking

Snapshot tutmanın bir maliyeti var. Sadece okuyacaksan bu iş boşa gider:

```csharp
// Liste ekranı: değiştirmeyeceğiz, snapshot tutmaya gerek yok
var liste = await db.Siparisler
    .AsNoTracking()
    .Where(s => s.Tutar > 1000)
    .ToListAsync();
```

Daha hızlıdır ve daha az bellek harcar.

**Tuzak:** Takip edilmeyen bir nesneyi değiştirirsen EF'in haberi olmaz:

```csharp
var s = await db.Siparisler.AsNoTracking().FirstAsync(x => x.Id == 5);
s.Tutar = 2000;
await db.SaveChangesAsync();   // Hiçbir şey olmaz! Nesne Detached
```

Kaydetmek için ya takipli çekersin ya da `db.Update(s)` çağırırsın.

**Kural:** Okuma için `AsNoTracking`, değiştireceksen takipli. GET endpoint'lerinde (listeleme) `AsNoTracking`, PUT/POST'ta (güncelleme) takipli.

### 💡 Mülakat notu: Change tracking

DbContext okuduğu entity'lerin snapshot'ını tutar; `SaveChanges` şimdiki hali snapshot'la karşılaştırıp sadece değişen kolonlar için SQL üretir. Durumlar: Added, Unchanged, Modified, Deleted, Detached. Sadece okuma yapılan sorgularda `AsNoTracking` performans ve bellek kazandırır; ama takip edilmeyen nesnedeki değişiklikler `SaveChanges` ile kaydedilmez.

## 3. parça: İlişkili veriyi yüklemek ve N+1

EF Core, ilişkili verileri (siparişin müşterisi, kalemleri) **kendiliğinden getirmez.** Üç yol var:

```csharp
// 1) Eager loading: tek sorguda JOIN ile hepsi gelir
var siparisler = await db.Siparisler.Include(s => s.Musteri).ToListAsync();

// 2) Explicit loading: sonradan, sen isteyince
await db.Entry(siparis).Reference(s => s.Musteri).LoadAsync();
await db.Entry(siparis).Collection(s => s.Kalemler).LoadAsync();

// 3) Lazy loading: property'ye dokununca kendiliğinden sorgu atar
//    (Microsoft.EntityFrameworkCore.Proxies paketi + UseLazyLoadingProxies + virtual navigation)
var ad = siparis.Musteri.Ad;   // arka planda gizli bir SELECT çalışır
```

### N+1 problemi

1 sorgu listeyi çeker, sonra **her satır için** 1 sorgu daha gider:

```csharp
var siparisler = await db.Siparisler.ToListAsync();   // 1 sorgu
foreach (var s in siparisler)
    Console.WriteLine(s.Musteri.Ad);                   // lazy loading: 100 sipariş = 100 sorgu daha
```

Garson örneği: 100 masanın siparişini tek seferde mutfağa götürmek yerine 100 kez ayrı ayrı gidip gelmek.

N+1'i öldürücü yapan şey **sorgu sayısı**: Her sorgu bir ağ turu (genelde 1-5 ms). 101 sorgu, 1 sorgunun yüz katı tur demek. Kodda masum görünür, loglarda ise aynı SQL'in yüzlerce kez tekrarlandığını görürsün.

**Çözüm:** `Include` ya da (çoğu zaman daha iyisi) `Select` ile projeksiyon. Lazy loading birçok projede bu yüzden hiç açılmaz.

### 💡 Mülakat notu: Yükleme stratejileri ve N+1

Eager loading (`Include`) ilişkili veriyi aynı sorguda JOIN ile getirir. Explicit loading sonradan, açıkça yükler. Lazy loading navigation property'ye ilk dokunulduğunda kendiliğinden sorgu atar. N+1: Liste için 1 sorgu + her eleman için 1 sorgu; genelde lazy loading ya da döngü içinde sorgudan çıkar. Loglarda aynı SQL'in tekrarlanmasından fark edilir. Çözüm `Include` ya da `Select` ile projeksiyon.

## 4. parça: Projeksiyon (Select) ve performans

`Include` bütün kolonları çeker. Ekranda 3 alan gösterecekken 20 kolonu çekmek israf. `Select` ile EF sadece istediğin kolonları SQL'e yazar:

```csharp
// Kötü: Siparis'in ve Musteri'nin bütün kolonları gelir, üstüne takip de edilir
var liste = await db.Siparisler.Include(s => s.Musteri).ToListAsync();

// İyi: sadece gereken kolonlar, tek sorgu, takip yok
var liste = await db.Siparisler
    .Select(s => new SiparisDto
    {
        Id = s.Id,
        Tutar = s.Tutar,
        MusteriAd = s.Musteri.Ad          // EF bunu JOIN'e çevirir, Include gerekmez
    })
    .ToListAsync();
// SELECT s."Id", s."Tutar", m."Ad" FROM "Siparisler" s JOIN "Musteriler" m ON ...
```

- `Select` ile DTO ya da anonim tip döndürünce change tracking devreye girmez; `AsNoTracking` gerekmez. Bu nesneler sadece okuma içindir: değiştirsen de `SaveChanges` bir şey yazmaz. Güncelleme için entity'yi takipli çekersin ya da `ExecuteUpdate` kullanırsın.
- `Select` içinden navigation property'ye ulaşmak **N+1 yaratmaz**, tek bir JOIN'e dönüşür.

Fırın örneği: Müşteri sadece simit istiyor, sen bütün vitrini paketliyorsun. `Select`, "sadece simidi ver" demek.

### Kartezyen patlama ve AsSplitQuery

**Koleksiyon** = bire-çok ilişkide "çok" taraf, yani liste olan navigation property (`Siparis.Kalemler`). `Siparis.Musteri` ise tek bir nesne.

Birden fazla koleksiyonu `Include` edersen tek JOIN'de satırlar **çarpılır**: 10 kalem × 5 ödeme = sipariş başına 50 satır. Buna **kartezyen patlama** denir.

```csharp
var siparisler = await db.Siparisler
    .Include(s => s.Kalemler)
    .Include(s => s.Odemeler)
    .AsSplitQuery()            // 1 büyük JOIN yerine her koleksiyon için ayrı sorgu (3 sorgu)
    .ToListAsync();
```

Zorunlu değil, bir **takas**: Tek sorguda gidiş-dönüş az ama çarpılan satırlarla veri şişer; split query'de birkaç gidiş-dönüş olur ama gelen veri az. Ayrıca sorgular arasında veri değişirse küçük bir tutarsızlık riski var. Koleksiyonlar büyükse split, küçükse tek sorgu. EF Core bu durumda uyarı da verir.

### Ek: Select ile SelectMany farkı

`Select` her elemanı **bir** şeye dönüştürür. `SelectMany` her elemanı **bir listeye** dönüştürür ve listeleri **tek düz listede birleştirir.**

```csharp
var a = siparisler.Select(s => s.Kalemler);       // [ [A, B], [C], [D, E] ]   → liste içinde liste
var b = siparisler.SelectMany(s => s.Kalemler);   // [A, B, C, D, E]            → tek düz liste
```

3 market poşeti: `Select` sana poşetleri verir, `SelectMany` hepsini masaya boşaltır.

```csharp
var toplamAdet = await db.Siparisler
    .Where(s => s.MusteriId == musteriId)
    .SelectMany(s => s.Kalemler)        // EF bunu JOIN'e çevirir
    .SumAsync(k => k.Adet);

// Üst elemanın bilgisini korumak için:
siparisler.SelectMany(s => s.Kalemler, (s, k) => new { SiparisId = s.Id, k.UrunAdi });
```

### Ek: Bu sorguların Big O'su

Bir veritabanı sorgusunun maliyeti büyük ölçüde **index olup olmamasına** bağlıdır. Index, kitabın arkasındaki dizin gibi.

N = tablodaki sipariş sayısı (1 milyon), k = o müşterinin sipariş sayısı (20):

- **`ToList` önce:** O(N) veri taşıma (1 milyon satır ağdan gelir) + bellekte filtre + lazy loading ile 2k+1 sorgu.
- **`Where` + `Select` önce, `MusteriId` üzerinde index varsa:** O(log N + k), sadece k satır taşınır, 1 sorgu.
- **Index yoksa:** Veritabanı yine bütün tabloyu tarar (O(N)), ama bu tarama veritabanının içinde yapılır ve ağdan sadece k satır gelir.

Asıl kazanç iki yerden: taşınan veri ve sorgu sayısı. "Sorgu ne kadar hızlı?" sorusunun cevabı hep şununla başlar: **"İlgili kolonda index var mı?"**

### 🧪 Alıştırma

Sipariş listesi sayfası yavaş açılıyor. Lazy loading açık. Kaç sorun var, nasıl düzeltirsin?

```csharp
var siparisler = await db.Siparisler.ToListAsync();
var sonuc = siparisler
    .Where(s => s.MusteriId == musteriId)
    .Select(s => new { s.Id, s.Tutar, MusteriAdi = s.Musteri.Ad, KalemSayisi = s.Kalemler.Count })
    .ToList();
```

<details>
<summary>Cevap</summary>

Dört sorun:

1. **Bütün tablo belleğe çekiliyor** (`ToListAsync` en başta), change tracker hepsini takip ediyor.
2. **Filtre bellekte çalışıyor**; `Where` SQL'e gitmiyor.
3. **N+1:** `s.Musteri.Ad` her sipariş için ayrı sorgu atıyor.
4. **İkinci N+1 ve gereksiz veri:** `s.Kalemler.Count` sadece bir sayı için her siparişin bütün kalemlerini yüklüyor.

Düzeltme: `Where` ve `Select`'i `ToListAsync`'ten önce yazmak.

```csharp
var sonuc = await db.Siparisler
    .Where(s => s.MusteriId == musteriId)
    .Select(s => new { s.Id, s.Tutar, MusteriAdi = s.Musteri.Ad, KalemSayisi = s.Kalemler.Count() })
    .ToListAsync();
```

```sql
SELECT s."Id", s."Tutar", m."Ad",
       (SELECT COUNT(*) FROM "Kalemler" AS k WHERE k."SiparisId" = s."Id")
FROM "Siparisler" AS s
INNER JOIN "Musteriler" AS m ON s."MusteriId" = m."Id"
WHERE s."MusteriId" = @musteriId
```

Tek sorgu, sadece o müşterinin siparişleri, sadece 4 kolon; kalem sayısını veritabanı hesaplıyor. Liste uzunsa sayfalama eklenir.

</details>

### 💡 Mülakat notu: Projeksiyon

`Select` ile sadece gereken kolonları çekmek, hem taşınan veriyi azaltır hem de change tracking maliyetini ortadan kaldırır; navigation'lara erişim tek bir JOIN'e dönüşür. Birden fazla koleksiyon Include'u kartezyen patlamaya yol açar; `AsSplitQuery` ile ayrı sorgulara bölünür (takas: daha fazla tur, daha az veri). `SelectMany` iç içe listeleri düzleştirir ve SQL'de JOIN'e çevrilir.

## 5. parça: Migration

Migration, C# modelindeki değişikliği veritabanı şemasına taşıyan, **sürümlenmiş** bir betik. Şemanın git geçmişi gibi.

```bash
dotnet ef migrations add SiparisNotEklendi    # modeldeki farkı bulur, Up/Down üretir
dotnet ef database update                     # bekleyenleri veritabanına uygular
dotnet ef migrations script --idempotent      # canlı ortam için SQL betiği
```

```csharp
public partial class SiparisNotEklendi : Migration
{
    protected override void Up(MigrationBuilder mb) =>
        mb.AddColumn<string>("Not", "Siparisler", nullable: true);

    protected override void Down(MigrationBuilder mb) =>
        mb.DropColumn("Not", "Siparisler");     // geri alma
}
```

- Hangi migration'ların uygulandığı veritabanındaki **`__EFMigrationsHistory`** tablosunda tutulur.
- **`ModelSnapshot`** dosyası modelin son migration anındaki halini saklar; yeni migration bu dosyayla karşılaştırılarak üretilir.
- **Canlıda uygulama açılırken `Migrate()` çağırmak risklidir:** Birden fazla kopya aynı anda çalıştırabilir, ve şema değişikliği uygulamanın yaşam döngüsüne bağlanmış olur. Tercih edilen: CI/CD'de idempotent script ya da migration bundle.
- **Üretilen migration'ı mutlaka gözden geçir.** Kolon adını değiştirmek gibi işlemleri EF bazen "drop + add" sanar ve veri kaybolur.

### Ek: "Snapshot" ne demek?

**Anlık fotoğraf:** Bir şeyin belli bir andaki halinin kopyası. Aynı kelime birkaç yerde geçiyor:

- **ModelSnapshot:** Modelin son migration anındaki fotoğrafı; EF yeni migration üretirken bununla karşılaştırıp farkı bulur.
- **Change tracking snapshot'ı:** Entity'nin okunduğu andaki fotoğrafı; `SaveChanges` neyin değiştiğini bununla anlar.
- **`IOptionsSnapshot`:** Ayarların istek başladığı andaki fotoğrafı; istek boyunca değişmez.

Options üçlüsü hatırlatma: `IOptions` Singleton, bir kez okur. `IOptionsSnapshot` Scoped, her istekte okur. `IOptionsMonitor` Singleton, her zaman güncel (BackgroundService için).

### 💡 Mülakat notu: Migration

Migration, model değişikliklerini sürümlenmiş betiklerle veritabanı şemasına taşır (Up/Down). Uygulananlar `__EFMigrationsHistory`'de, modelin son hali `ModelSnapshot`'ta tutulur. Canlıda uygulama başlarken otomatik `Migrate()` yerine CI/CD'de idempotent script ya da bundle tercih edilir. Üretilen migration gözden geçirilmelidir; yeniden adlandırma gibi işlemler veri kaybına yol açabilir.

## 6. parça: SaveChanges ve transaction

`SaveChanges` tek başına bir **transaction**'dır: O ana kadar biriken bütün INSERT, UPDATE ve DELETE'ler ya hep birlikte yazılır ya hiçbiri yazılmaz.

```csharp
siparis.Durum = "Odendi";
db.Odemeler.Add(odeme);
await db.SaveChangesAsync();   // ikisi aynı transaction'da: ya ikisi ya hiçbiri
```

Garson bütün siparişleri tek fişte mutfağa verir; fiş ya tamamen kabul edilir ya tamamen geri döner.

Birden fazla `SaveChanges`'ı tek bir işlem gibi yönetmek gerekirse transaction'ı kendin açarsın:

```csharp
await using var tx = await db.Database.BeginTransactionAsync();
try
{
    db.Siparisler.Add(siparis);
    await db.SaveChangesAsync();          // siparis.Id artık belli

    db.Faturalar.Add(new Fatura { SiparisId = siparis.Id });
    await db.SaveChangesAsync();

    await tx.CommitAsync();               // ikisi birlikte kalıcı olur
}
catch
{
    await tx.RollbackAsync();             // biri patlarsa hepsi geri alınır
    throw;
}
```

Çoğu zaman buna gerek kalmaz: Navigation property ile `siparis.Fatura = new Fatura()` deyip tek `SaveChanges` çağırırsın, Id'leri EF kendisi bağlar.

**Transaction sadece bu veritabanını kapsar.** RabbitMQ'ya mesaj göndermek bu transaction'ın içinde değildir. **Outbox** deseni bunun için var: İş verisi ve gönderilecek mesaj aynı `SaveChanges` içinde, aynı transaction'da yazılır; ya ikisi birlikte yazılır ya hiçbiri. Mesajı ayrı bir süreç daha sonra kuyruğa iletir.

### Ek: DDD'de neden navigation yerine Id?

DDD'de bir aggregate, **başka bir aggregate'e nesneyle değil, sadece Id'siyle** referans verir: `Siparis`, `Musteri` nesnesini değil `MusteriId`'yi tutar. Böylece her aggregate kendi sınırında kalır ve tek bir transaction'da yanlışlıkla iki aggregate değiştirilemez. **Aggregate'in içinde** ise (Sipariş ile kalemleri arası) navigation kullanmak serbesttir.

### 💡 Mülakat notu: SaveChanges ve transaction

`SaveChanges` kendi başına atomik bir transaction'dır. Birden fazla `SaveChanges`'ı birleştirmek için `BeginTransactionAsync` + `CommitAsync`/`RollbackAsync` kullanılır; ama çoğu zaman navigation property'lerle tek `SaveChanges` yeterlidir. Transaction sadece veritabanını kapsar; mesaj kuyruğuyla tutarlılık için outbox kullanılır.

## 7. parça: Concurrency ve DbContext'in ömrü

### Sorun: kaybolan güncelleme (lost update)

```text
Ali:   ürünü okur → Stok = 10
Ayşe:  ürünü okur → Stok = 10
Ali:   Stok = 9 yazar
Ayşe:  Stok = 9 yazar        ← 8 olmalıydı, Ali'nin güncellemesi kayboldu
```

Thread konusundaki race condition'ın veritabanındaki hali. C#'taki `lock` işe yaramaz: İstekler farklı sunucularda olabilir.

### Optimistic ve pessimistic farkı

- **Pessimistic (kötümser):** "Biri kesin araya girecek." → **Önce kilitle, sonra çalış.**
- **Optimistic (iyimser):** "Muhtemelen kimse araya girmez." → **Kilitlemeden çalış, kaydederken kontrol et.**

**Pessimistic: tuvalet kapısının kilidi.** Giren kapıyı kilitler, diğerleri bekler.

```text
Ali:   satırı KİLİTLEYEREK okur (FOR UPDATE) → Stok = 10
Ayşe:  kilitli, BEKLER...
Ali:   Stok = 9 yazar, transaction biter → kilit açılır
Ayşe:  şimdi okur → 9, 8 yazar
```

Ayşe hata almadı ama **bekledi.**

**Optimistic: Google Docs / Wikipedia.** Herkes düzenler; kaydederken "sen açtıktan sonra biri değiştirdi mi?" kontrol edilir.

```text
Ali:   okur → Stok = 10, sürüm = 1
Ayşe:  okur → Stok = 10, sürüm = 1
Ali:   "sürüm hâlâ 1 ise Stok = 9" → oldu, sürüm = 2
Ayşe:  "sürüm hâlâ 1 ise Stok = 9" → OLMADI → hata → tekrar okur (9) → 8 yazar
```

Ayşe beklemedi ama **hata alıp tekrar denedi.**

| | Pessimistic | Optimistic |
| --- | --- | --- |
| Kilit | Okurken, baştan | Yok |
| Kontrol | Gerek yok | Kaydederken (sürüm aynı mı?) |
| İkinci kişi | Bekler | Hata alır, tekrar dener |
| Ne zaman iyi? | Çakışma sık, çok adımlı işlem | Çakışma nadir |
| Riski | Bekleme, tıkanma, deadlock | Çakışma sıksa sürekli hata ve retry |
| Örnek | Kütüphaneden kitap ödünç almak | Wikipedia'da madde düzenlemek |

### Optimistic concurrency kodda

```csharp
// PostgreSQL: xmin sistem kolonu, satır her güncellendiğinde değişir
modelBuilder.Entity<Urun>().Property<uint>("xmin").IsRowVersion();

// SQL Server: [Timestamp] public byte[] RowVersion { get; set; } = null!;

// Sadece belirli bir kolonu kontrol etmek için: [ConcurrencyCheck] public int Stok { get; set; }
```

```sql
UPDATE "Urunler" SET "Stok" = 9
WHERE "Id" = 1 AND xmin = 12345;      -- 0 satır etkilenirse biri araya girmiş
```

```csharp
try
{
    await db.SaveChangesAsync();
}
catch (DbUpdateConcurrencyException ex)
{
    // Seçenek 1: kullanıcıya bildir
    return Results.Conflict("Kayıt başka biri tarafından değiştirildi, yenileyip tekrar deneyin.");

    // Seçenek 2: güncel veriyi okuyup tekrar dene
    // await ex.Entries.Single().ReloadAsync(); ... tekrar SaveChanges
}
```

### Pessimistic concurrency kodda

```csharp
await using var tx = await db.Database.BeginTransactionAsync();
var urun = await db.Urunler
    .FromSql($"SELECT * FROM \"Urunler\" WHERE \"Id\" = {id} FOR UPDATE")   // satır kilitlendi
    .SingleAsync();
urun.Stok -= 1;
await db.SaveChangesAsync();
await tx.CommitAsync();              // kilit burada bırakılır
```

EF Core'un LINQ'te `FOR UPDATE` karşılığı yok, raw SQL gerekir.

### Üçüncü yol: atomik güncelleme

Basit bir sayaç düşürme için çoğu zaman en iyisi:

```csharp
var etkilenen = await db.Urunler
    .Where(u => u.Id == id && u.Stok > 0)
    .ExecuteUpdateAsync(s => s.SetProperty(u => u.Stok, u => u.Stok - 1));
// UPDATE "Urunler" SET "Stok" = "Stok" - 1 WHERE "Id" = @id AND "Stok" > 0

if (etkilenen == 0) return Results.Conflict("Stok yok");
```

Önce okuma yok, retry yok, kilit sadece tek komut boyunca. Kontrol ve düşürme tek SQL'de.

**Bilet senaryosu:** Binlerce kişi aynı 100 bilete saldırıyor. Optimistic'te her turda sadece 1 kişi kazanır, gerisi sürekli hata alıp tekrar dener ve veritabanı boşa giden okuma/güncellemeyle boğulur. Pessimistic'te herkes sırada bekler. Atomik güncellemede her istek tek komutta ya bileti alır ya da anında "tükendi" görür. Çok daha büyük ölçekte sayaç Redis'e taşınır (`DECR`) ya da bekleme odası kullanılır.

Kural: **Çakışma nadirse optimistic; sık ve iş basit bir sayaçsa atomik güncelleme; sık ve işlem çok adımlıysa pessimistic.**

TicketReserve bağlantısı: Koltuk satışında xmin (optimistic) + unique index; koltuk Redis'le önceden kilitlendiği için veritabanında çakışma nadir, optimistic yerinde.

### DbContext'in ömrü

1. **Scoped, istek başına bir tane.** İstek bitince dispose edilir, change tracker temizlenir.
2. **Thread-safe değil.** Aynı context ile aynı anda iki işlem yapılamaz:

```csharp
var t1 = db.Siparisler.ToListAsync();
var t2 = db.Urunler.ToListAsync();
await Task.WhenAll(t1, t2);
// ❌ InvalidOperationException: A second operation was started on this context instance...
```

   Bu bir race condition değil, Redis kilidi ya da xmin ile çözülmez. Çözüm: sırayla `await` etmek ya da gerçekten paralel gerekiyorsa ayrı context'ler.

3. **Singleton içinde doğrudan kullanılmaz** (captive dependency):

```csharp
// Seçenek A: her iş birimi için scope
public class TemizlikJob(IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using (var scope = scopeFactory.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                // işi yap
            }
            await Task.Delay(TimeSpan.FromMinutes(5), ct);
        }
    }
}

// Seçenek B: IDbContextFactory
builder.Services.AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(cs));
await using var db = await factory.CreateDbContextAsync(ct);
```

4. **Uzun ömürlü context kötüdür:** change tracker şişer, nesneler bayatlar. **Bir context = bir iş birimi** (bir istek, bir mesaj, worker'da bir tur).
5. **`AddDbContextPool`:** Çok yüksek trafikte context nesneleri havuzda tutulup yeniden kullanılır (ThreadPool mantığı).

### 💡 Mülakat notu: Concurrency

Lost update: İki işlem aynı veriyi okuyup üzerine yazınca biri kaybolur. Optimistic concurrency kilit tutmaz, kaydederken sürümü kontrol eder (PostgreSQL'de xmin, SQL Server'da rowversion); çakışmada `DbUpdateConcurrencyException` fırlar ve kullanıcıya bildirilir ya da yeniden denenir. Pessimistic concurrency okurken satırı kilitler (`FOR UPDATE`), diğerleri bekler. Basit sayaçlarda en iyisi atomik `UPDATE ... WHERE Stok > 0` (`ExecuteUpdate`). DbContext Scoped'dır, thread-safe değildir, Singleton'larda `IServiceScopeFactory` ya da `IDbContextFactory` ile kullanılır.

## 8. parça: Toplu işlemler, raw SQL ve performans

### ExecuteUpdate ve ExecuteDelete (EF Core 7+)

```csharp
// Normal yöntem: 10.000 satır belleğe, hepsi takip ediliyor, 10.000 UPDATE
var eskiler = await db.Siparisler.Where(s => s.Tarih < sinir).ToListAsync();
foreach (var s in eskiler) s.Arsivlendi = true;
await db.SaveChangesAsync();

// Toplu yöntem: tek komut, hiçbir şey belleğe gelmez
await db.Siparisler
    .Where(s => s.Tarih < sinir)
    .ExecuteUpdateAsync(s => s.SetProperty(x => x.Arsivlendi, true));

await db.Loglar.Where(l => l.Tarih < sinir).ExecuteDeleteAsync();
```

- **Change tracker'ı atlar:** Context'te takip edilen aynı satırlar bayat kalır.
- **`SaveChanges` olmadan hemen çalışır.** Başka değişikliklerle aynı transaction'da olması gerekiyorsa transaction elle açılır.

### Toplu ekleme

```csharp
// ❌ 10.000 ayrı veritabanı turu
foreach (var urun in urunler) { db.Urunler.Add(urun); await db.SaveChangesAsync(); }

// ✅ Tek SaveChanges, EF komutları gruplayarak (batching) gönderir
db.Urunler.AddRange(urunler);
await db.SaveChangesAsync();
```

Yüz binlerce satırda veritabanının toplu yükleme özelliği (PostgreSQL `COPY`, SQL Server `SqlBulkCopy`) ya da parçalara bölüp her parçadan sonra `ChangeTracker.Clear()`.

### Raw SQL

```csharp
var siparisler = await db.Siparisler
    .FromSql($"SELECT * FROM \"Siparisler\" WHERE \"Tutar\" > {minTutar}")   // {minTutar} → parametre
    .Where(s => s.Durum == "Aktif")
    .ToListAsync();

var ozet = await db.Database
    .SqlQuery<GunlukCiro>($"SELECT \"Tarih\"::date AS \"Gun\", SUM(\"Tutar\") AS \"Toplam\" FROM \"Siparisler\" GROUP BY 1")
    .ToListAsync();

await db.Database.ExecuteSqlAsync($"UPDATE \"Urunler\" SET \"Fiyat\" = \"Fiyat\" * 1.1 WHERE \"KategoriId\" = {kategoriId}");
```

**SQL injection:** `FromSql`, `SqlQuery`, `ExecuteSqlAsync` içindeki `{...}` değerleri otomatik parametreye çevrilir, güvenlidir. Metni kendin birleştirip `FromSqlRaw`'a verirsen güvenli değildir:

```csharp
// ❌ arama kutusuna  ' OR 1=1 --  yazılırsa bütün tablo döner
db.Urunler.FromSqlRaw("SELECT * FROM \"Urunler\" WHERE \"Ad\" = '" + aranan + "'");
```

**Dapper:** Raw SQL sonuçlarını çok hızlı nesnelere çeviren küçük kütüphane. Bazı ekipler yazmayı EF Core ile, yoğun okumayı Dapper ile yapar.

### Performans kontrol listesi

"EF Core uygulaman yavaş, neye bakarsın?"

1. **Üretilen SQL'e bak** (loglar, `ToQueryString()`).
2. **N+1 var mı?** → `Include` ya da `Select`.
3. **Gereğinden fazla veri mi?** → Filtre `ToList`'ten önce, `Select` ile sadece gereken kolonlar, sayfalama.
4. **Okumalarda tracking açık mı?** → `AsNoTracking`.
5. **Birden fazla koleksiyon Include'u?** → `AsSplitQuery`.
6. **Index var mı?** → `EXPLAIN ANALYZE` (SQL konusu).
7. **Toplu işler tek tek mi?** → `ExecuteUpdate`/`ExecuteDelete`, `AddRange`.
8. **Her şey async mi?** → `ToListAsync`, `SaveChangesAsync` (threadpool lab'i).

Bonus: Çok sık çalışan sorgular için compiled query (`EF.CompileAsyncQuery`).

### 💡 Mülakat notu: Toplu işlemler ve performans

`ExecuteUpdate`/`ExecuteDelete` belleğe çekmeden tek SQL ile toplu güncelleme ve silme yapar; change tracker'ı atlar. Toplu eklemede tek `SaveChanges` (batching), çok büyük verilerde veritabanının bulk özellikleri. Raw SQL için `FromSql`/`SqlQuery` kullanılır; interpolasyon parametreye çevrilir, string birleştirme SQL injection'a açıktır. Performans sorunlarında önce üretilen SQL'e, N+1'e, gereksiz veriye, tracking'e ve index'lere bakılır.

---

## Lab: N+1

`Lab-NPlusOne/` klasöründe. "Son 50 sipariş" ekranı (müşteri adı + kalem sayısı) dört yöntemle doldurulup gönderilen SQL sayısı ve süre ölçülür: lazy loading, `ToList` önce, `Include`, `Select`. Asıl ders: 1. ve 4. yöntemde `Select` satırı neredeyse aynı; tek fark `ToList`'ten önce mi sonra mı yazıldığı. Sonuç 100'ü aşkın sorgu ile 1 sorgu arasındaki fark. Çalıştırma ve sonuçlar lab'in README'sinde.

---

## Tekrar için tek sayfalık özet

| Konu | Tek cümlede | Akılda kalsın diye |
| --- | --- | --- |
| ORM | LINQ'i SQL'e, satırları nesnelere çevirir | Tercüman |
| Entity / DbSet / DbContext | Tablo satırı / tablo (repository) / oturum (unit of work) | |
| IQueryable | Sorgu tarifi; `ToList` ile SQL'e gider | `ToList` sorgunun bittiği yer |
| DbContext yaşam süresi | Scoped: thread-safe değil, change tracker istek başına | |
| Change tracking | Snapshot ile karşılaştırıp sadece değişeni yazar | Garsonun hafızası |
| AsNoTracking | Okumada hız ve bellek; değişiklik kaydedilmez | |
| Eager / explicit / lazy | Include / sonradan Load / dokununca sorgu | |
| N+1 | 1 liste sorgusu + her satıra 1 sorgu | Mutfağa 100 kez gidip gelmek |
| Select projeksiyonu | Sadece gereken kolonlar, tracking yok, JOIN | Sadece simidi ver |
| Kartezyen patlama | Birden fazla koleksiyon Include'u satırları çarpar → AsSplitQuery | |
| SelectMany | Liste içindeki listeleri düzleştirir | Poşetleri masaya boşaltmak |
| Migration | Sürümlenmiş şema değişikliği; history tablosu + ModelSnapshot | Şemanın git geçmişi |
| SaveChanges | Kendi başına transaction | Tek fiş |
| Outbox | Veri + mesaj aynı transaction'da | |
| Optimistic | Kilitleme, kaydederken sürüm kontrol et (xmin) | Wikipedia |
| Pessimistic | Okurken kilitle (FOR UPDATE) | Kütüphane kitabı |
| Atomik güncelleme | Kontrol + değişiklik tek SQL (ExecuteUpdate) | Numaratör |
| DbContext + Singleton | IServiceScopeFactory ya da IDbContextFactory | |
| ExecuteUpdate/Delete | Belleğe çekmeden toplu işlem | |
| Raw SQL | FromSql/SqlQuery parametreli; FromSqlRaw + string birleştirme = injection | |
| Performans | SQL'e bak, N+1, gereksiz veri, tracking, index, toplu iş, async | |
