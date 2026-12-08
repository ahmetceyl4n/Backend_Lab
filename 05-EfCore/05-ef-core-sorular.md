# 5. Entity Framework Core: Mülakat Soruları

Önce sesli cevapla (mülakattaymış gibi, 30-60 saniye), sonra cevabı aç. ⭐ işaretliler en sık sorulanlar.

---

## A. Temeller

### 1. ⭐ ORM nedir? EF Core ne işe yarar?

<details>
<summary>Cevap</summary>

ORM (Object-Relational Mapper), ilişkisel veritabanındaki tablolar/satırlar ile koddaki sınıflar/nesneler arasındaki çeviriyi yapan araçtır. EF Core, LINQ sorgularını SQL'e çevirir, sonuç satırlarını nesnelere dönüştürür (materialization), nesnelerdeki değişiklikleri takip edip INSERT/UPDATE/DELETE üretir ve şema değişikliklerini migration'larla yönetir.

</details>

### 2. DbContext ve DbSet nedir? Repository ve Unit of Work ile ilişkisi ne?

<details>
<summary>Cevap</summary>

DbSet bir tabloya erişimi temsil eder; sorgular onunla başlar. Pratikte bir repository'dir. DbContext bir oturumdur: bağlantıyı yönetir, okunan entity'leri takip eder ve değişiklikleri `SaveChanges` ile tek transaction'da kaydeder. Pratikte bir unit of work'tür. Bu yüzden EF Core üzerine generic repository yazmak çoğu zaman gereksizdir.

</details>

### 3. ⭐ DbContext hangi yaşam süresiyle kaydedilir? Neden?

<details>
<summary>Cevap</summary>

`AddDbContext` ile **Scoped**, yani HTTP isteği başına bir tane. Sebepleri: DbContext thread-safe değildir (aynı anda birden fazla istek kullanmamalı) ve change tracker istek bitince temizlenmelidir; yoksa takip edilen nesneler birikir, bellek şişer ve bayat veri görülür.

</details>

### 4. ⭐ IQueryable ile IEnumerable farkı nedir? EF Core'da neden önemli?

<details>
<summary>Cevap</summary>

`IQueryable` bir sorgu tarifidir (expression tree); üzerine eklenen `Where`, `OrderBy`, `Select` SQL'e çevrilir ve `ToListAsync` gibi bir çağrıyla veritabanında çalışır. `IEnumerable` üzerindeki işlemler bellekte, C# ile çalışır. `ToList()` sorgunun bittiği noktadır: Filtre ondan önce yazılırsa SQL'e gider, sonra yazılırsa bütün tablo belleğe çekilip filtre C#'ta yapılır.

</details>

### 5. Sorgunun içinde kendi yazdığın bir C# metodunu kullanırsan ne olur?

<details>
<summary>Cevap</summary>

Veritabanı o metodu bilmediği için EF Core sorguyu SQL'e çeviremez ve "could not be translated" hatası verir. EF Core 3'ten önce bu durumda bütün tablo sessizce belleğe çekilirdi; artık açıkça hata veriliyor. Çözüm: mantığı SQL'e çevrilebilir yazmak ya da gerekiyorsa veriyi önce bilerek çekmek.

</details>

---

## B. Change tracking ve yükleme

### 6. ⭐ Change tracking nedir? Entity durumları nelerdir?

<details>
<summary>Cevap</summary>

DbContext okuduğu her entity'nin bir snapshot'ını tutar; `SaveChanges` çağrılınca şimdiki hali snapshot'la karşılaştırır ve sadece değişen kolonlar için SQL üretir (`Update` çağırmak gerekmez). Durumlar: Added (INSERT), Unchanged, Modified (UPDATE), Deleted (DELETE), Detached (takip edilmiyor).

</details>

### 7. ⭐ AsNoTracking ne işe yarar? Ne zaman kullanmazsın?

<details>
<summary>Cevap</summary>

Okunan entity'lerin takip edilmemesini sağlar: snapshot tutulmaz, daha hızlı ve daha az bellek. Sadece okuma yapılan sorgularda (listeleme, GET endpoint'leri) kullanılır. Değişiklik yapıp kaydedeceğin entity'lerde kullanılmaz; çünkü takip edilmeyen nesnedeki değişikliği `SaveChanges` görmez ve hiçbir şey yazılmaz (ya takipli çekilir ya da `Update` çağrılır).

</details>

### 8. ⭐ Eager, explicit ve lazy loading farkı nedir?

<details>
<summary>Cevap</summary>

- **Eager:** `Include` ile ilişkili veri ana sorguyla birlikte, JOIN ile gelir.
- **Explicit:** Ana veri geldikten sonra `db.Entry(x).Reference(...).LoadAsync()` / `Collection(...).LoadAsync()` ile açıkça yüklenir.
- **Lazy:** Navigation property'ye ilk dokunulduğunda kendiliğinden sorgu atılır (Proxies paketi, `UseLazyLoadingProxies`, virtual navigation'lar). Kolay ama N+1'e en açık yöntemdir.

</details>

### 9. ⭐ N+1 problemi nedir? Nasıl fark eder, nasıl çözersin?

<details>
<summary>Cevap</summary>

Bir listeyi 1 sorguyla çekip sonra her eleman için ilişkili veriye ayrı bir sorgu atmak: 100 eleman = 101 sorgu. Genelde lazy loading ya da döngü içinde sorgudan çıkar. Her sorgu bir ağ turu olduğu için maliyet sorgu sayısıyla katlanır. Fark etmek için üretilen SQL loglarına bakılır: aynı sorgunun farklı parametrelerle yüzlerce kez tekrarlandığı görülür. Çözüm: `Include` ya da daha iyisi `Select` ile projeksiyon (navigation'a erişim tek JOIN'e dönüşür).

</details>

### 10. ⭐ Include ile Select (projeksiyon) arasında nasıl seçim yaparsın?

<details>
<summary>Cevap</summary>

`Include` entity'leri bütün kolonlarıyla getirir; entity'yi değiştirip kaydedeceksen ya da gerçekten tamamına ihtiyacın varsa kullanılır. `Select` sadece gereken kolonları DTO'ya çeker, change tracking yapmaz, navigation'lara erişimi JOIN'e çevirir ve `Count()` gibi hesapları veritabanında yapar. Okuma/listeleme ekranları için genelde `Select` daha iyidir. `Select` ile gelen DTO'lar kaydedilemez.

</details>

### 11. Kartezyen patlama nedir? AsSplitQuery ne zaman kullanılır?

<details>
<summary>Cevap</summary>

Birden fazla koleksiyon navigation'ı (ör. siparişin kalemleri ve ödemeleri) tek sorguda Include edilince JOIN satırları çarpılır (10 kalem × 5 ödeme = 50 satır). `AsSplitQuery` her koleksiyonu ayrı sorguyla çeker. Bir takastır: daha fazla gidiş-dönüş, daha az veri; sorgular arasında veri değişirse küçük tutarsızlık riski. Koleksiyonlar büyükse split, küçükse tek sorgu.

</details>

### 12. Select ile SelectMany farkı nedir?

<details>
<summary>Cevap</summary>

`Select` her elemanı bir şeye dönüştürür; dönüştürdüğün şey bir listeyse sonuç liste içinde liste olur. `SelectMany` her elemanı bir listeye dönüştürüp hepsini tek düz listede birleştirir. Örnek: `siparisler.SelectMany(s => s.Kalemler)` bütün siparişlerin kalemlerini tek listede verir; EF Core bunu JOIN'e çevirir.

</details>

### 13. Bu kodda kaç sorun var? (Lazy loading açık)

```csharp
var siparisler = await db.Siparisler.ToListAsync();
var sonuc = siparisler
    .Where(s => s.MusteriId == musteriId)
    .Select(s => new { s.Id, MusteriAdi = s.Musteri.Ad, KalemSayisi = s.Kalemler.Count })
    .ToList();
```

<details>
<summary>Cevap</summary>

Dört: (1) bütün tablo belleğe çekiliyor ve takip ediliyor, (2) filtre bellekte çalışıyor, (3) `s.Musteri.Ad` her sipariş için ayrı sorgu (N+1), (4) `s.Kalemler.Count` her siparişin bütün kalemlerini yüklüyor (ikinci N+1). Düzeltme: `Where` ve `Select`'i `ToListAsync`'ten önce yazmak; tek sorgu, JOIN ve `COUNT` veritabanında.

</details>

---

## C. Migration ve transaction

### 14. ⭐ Migration nedir? EF Core hangi migration'ların uygulandığını nasıl bilir?

<details>
<summary>Cevap</summary>

Model değişikliğini veritabanı şemasına taşıyan, sürümlenmiş betik (Up ve Down). `dotnet ef migrations add` farkı bulup migration üretir, `database update` uygular. Uygulananlar veritabanındaki `__EFMigrationsHistory` tablosunda tutulur; modelin son hali `ModelSnapshot` dosyasındadır ve yeni migration bununla karşılaştırılarak üretilir.

</details>

### 15. Canlı ortamda migration'ları nasıl uygularsın? Uygulama açılırken `Migrate()` çağırmanın riski ne?

<details>
<summary>Cevap</summary>

Tercih edilen: CI/CD'de idempotent SQL script (`migrations script --idempotent`) ya da migration bundle ile, deploy adımı olarak. Uygulama açılışında `Migrate()` riskli: birden fazla kopya aynı anda migration çalıştırmaya çalışabilir, uygulamaya şema değiştirme yetkisi gerekir, hata olursa uygulama açılmaz. Ayrıca üretilen migration gözden geçirilmeli; yeniden adlandırmayı drop + add sanıp veri silebilir.

</details>

### 16. ⭐ SaveChanges bir transaction mıdır? Elle transaction ne zaman açarsın?

<details>
<summary>Cevap</summary>

Evet, `SaveChanges` kendi başına atomiktir: içindeki bütün değişiklikler ya birlikte yazılır ya hiçbiri. Birden fazla `SaveChanges`'ı (ya da EF + raw SQL'i) tek işlem gibi yönetmek gerekirse `BeginTransactionAsync` + `CommitAsync`/`RollbackAsync` kullanılır. Çoğu zaman navigation property'lerle tek `SaveChanges` yeterlidir.

</details>

### 17. Veritabanı transaction'ı RabbitMQ'ya mesaj göndermeyi de kapsar mı?

<details>
<summary>Cevap</summary>

Hayır, sadece veritabanını kapsar. Veriyi kaydedip mesajı gönderemezsen ya da mesajı gönderip veriyi kaydedemezsen tutarsızlık olur (dual write). Çözüm outbox: mesaj da aynı transaction'da bir outbox tablosuna yazılır, ayrı bir süreç sonra kuyruğa iletir.

</details>

---

## D. Concurrency ve DbContext

### 18. ⭐ Lost update nedir?

<details>
<summary>Cevap</summary>

İki işlem aynı veriyi okuyup ikisi de kendi hesapladığı değeri yazınca, birinin güncellemesinin kaybolması. Örnek: stok 10, iki istek okur, ikisi de 9 yazar; sonuç 8 olmalıydı.

</details>

### 19. ⭐ Optimistic ve pessimistic concurrency farkı nedir?

<details>
<summary>Cevap</summary>

- **Optimistic:** Kilit tutulmaz; kaydederken satırın sürümünün okunduğundan beri değişip değişmediği kontrol edilir (PostgreSQL'de xmin, SQL Server'da rowversion). Değiştiyse UPDATE 0 satır etkiler ve `DbUpdateConcurrencyException` fırlar; kullanıcıya bildirilir ya da yeniden denenir. Çakışma nadirse iyi.
- **Pessimistic:** Okurken satır kilitlenir (`SELECT ... FOR UPDATE`), diğerleri transaction bitene kadar bekler. Çakışma sık ve işlem çok adımlıysa iyi; bekleme ve deadlock riski var. EF Core'da raw SQL gerekir.

Optimistic'te ikinci kişi hata alıp tekrar dener, pessimistic'te bekler.

</details>

### 20. ⭐ Binlerce kullanıcı aynı anda son 100 bilete saldırıyor. Hangi yöntemi kullanırsın?

<details>
<summary>Cevap</summary>

Atomik güncelleme: `UPDATE Etkinlikler SET KalanBilet = KalanBilet - 1 WHERE Id = @id AND KalanBilet > 0` (EF Core'da `ExecuteUpdateAsync`). Etkilenen satır 0 ise tükenmiştir. Önce okuma yok, retry yok, kilit sadece tek komut boyunca. Optimistic burada her turda sadece bir kişiyi kazandırır, gerisi sürekli retry yapar; pessimistic'te herkes sırada bekler. Çok daha büyük ölçekte sayaç Redis'e (`DECR`) taşınır ya da bekleme odası kullanılır.

</details>

### 21. ⭐ Aynı DbContext ile iki sorguyu `Task.WhenAll` ile aynı anda çalıştırırsan ne olur?

<details>
<summary>Cevap</summary>

`InvalidOperationException: A second operation was started on this context instance...` hatası alınır, çünkü DbContext thread-safe değildir ve aynı anda tek işlem yapabilir. Bu bir race condition değildir; kilit ya da xmin ile çözülmez. Sorgular sırayla await edilir; gerçekten paralel gerekiyorsa her biri için ayrı context (`IDbContextFactory`) kullanılır.

</details>

### 22. ⭐ BackgroundService gibi Singleton bir servis içinde DbContext nasıl kullanılır?

<details>
<summary>Cevap</summary>

Constructor'dan alınmaz (captive dependency: Scoped context Singleton'ın içinde sonsuza kadar yaşar). Ya `IServiceScopeFactory` ile her iş birimi (her tur, her mesaj) için scope açılıp context oradan alınır, ya da `IDbContextFactory<T>` ile kısa ömürlü context oluşturulur. Kural: bir context = bir iş birimi.

</details>

---

## E. Toplu işlemler ve performans

### 23. ExecuteUpdate/ExecuteDelete nedir? Normal yöntemden farkı ne?

<details>
<summary>Cevap</summary>

EF Core 7+ ile gelen, satırları belleğe çekmeden tek bir UPDATE/DELETE komutu gönderen yöntemler. Normal yöntemde satırlar okunur, takip edilir ve her biri için ayrı komut üretilir. Dikkat: change tracker'ı atlarlar (context'teki aynı nesneler bayat kalır) ve `SaveChanges` beklemeden hemen çalışırlar.

</details>

### 24. 10.000 satır eklemenin doğru yolu nedir?

<details>
<summary>Cevap</summary>

Döngüde her satır için `SaveChanges` çağırmak yerine `AddRange` + tek `SaveChanges` (EF komutları gruplayarak gönderir). Çok büyük verilerde veritabanının bulk özellikleri (PostgreSQL `COPY`, SQL Server `SqlBulkCopy`) ya da parçalara bölüp her parçadan sonra `ChangeTracker.Clear()`.

</details>

### 25. ⭐ EF Core'da raw SQL kullanırken SQL injection'a nasıl düşülür, nasıl korunulur?

<details>
<summary>Cevap</summary>

`FromSql`, `SqlQuery`, `ExecuteSqlAsync` interpolasyondaki değerleri (`{deger}`) otomatik olarak parametreye çevirir; güvenlidir. Kullanıcı girdisini string birleştirerek `FromSqlRaw`/`ExecuteSqlRaw`'a vermek ise injection'a açıktır (`' OR 1=1 --`). Kural: değerler her zaman parametre olarak gider.

</details>

### 26. ⭐ "EF Core uygulamam yavaş" dendiğinde neye bakarsın?

<details>
<summary>Cevap</summary>

Önce üretilen SQL'e (loglar, `ToQueryString`). Sonra: N+1 var mı, gereğinden fazla satır/kolon çekiliyor mu (filtre ToList'ten önce mi, `Select` kullanılıyor mu, sayfalama var mı), okumalarda tracking açık mı, birden fazla koleksiyon Include'u var mı (`AsSplitQuery`), WHERE/JOIN kolonlarında index var mı (`EXPLAIN ANALYZE`), toplu işler tek tek mi yapılıyor, her şey async mi.

</details>

---

## Senaryo soruları

### 27. "Projende EF Core'u nasıl kullandın?"

<details>
<summary>Cevap için ipucu</summary>

Kendi projenden somut örnek: DbContext'in Scoped kaydı, okuma sorgularında `AsNoTracking` ya da projeksiyon, ilişkili veriyi nasıl yüklediğin, migration'ları nasıl uyguladığın ve TicketReserve'deki xmin + unique index ile çift satışı nasıl engellediğin. N+1 lab'indeki ölçümleri anlatmak ("aynı ekran 100'ü aşkın sorgu yerine 1 sorguyla") çok güçlü bir cevap olur.

</details>

### 28. "Generic repository yazar mısın?"

<details>
<summary>Cevap için ipucu</summary>

DbSet zaten repository, DbContext zaten unit of work; generic repository çoğu zaman EF'in özelliklerini (Include, projeksiyon, AsNoTracking) kısıtlayan gereksiz bir katmandır. Aggregate'e özel, anlamlı metotları olan repository'ler ise (ör. `KalemleriyleGetirAsync`) sorguları tek yerde toplamak için faydalıdır. Karar projeye ve ekibe göre, gerekçesiyle verilir.

</details>
