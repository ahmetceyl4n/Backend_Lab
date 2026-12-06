# 3. ASP.NET Core Temelleri: Notlar

Bu dosya 3. konunun birleşik notudur: her parçanın anlatımı, günlük hayattan benzetmeler, kod örnekleri, 💡 mülakat notları ve alıştırmalar (cevaplar gizli; önce kendin cevapla, sonra aç).

**İçindekiler**

1. Servis yaşam süreleri: Singleton, Scoped, Transient
2. Captive dependency (+ IServiceScopeFactory, SemaphoreSlim hatırlatması)
3. Request pipeline ve middleware (+ short-circuit, Use/Run/Map, sıra, middleware sınıfı, RequestDelegate)
4. Middleware ile filter farkı
5. Routing, controller ve minimal API (+ action, endpoint)
6. Model binding ve validation (+ header nedir)
7. Configuration ve Options pattern (+ eager/lazy)
8. Logging (+ stack trace, `throw` ve `throw ex`)
9. Global exception handling ve ProblemDetails
10. Rate limiting
- Tekrar için tek sayfalık özet (en sonda)

---

## 1. parça: Servis yaşam süreleri (Singleton, Scoped, Transient)

DI container'a bir servis kaydederken iki şey söylüyorsun: **"bu interface istenince hangi sınıfı ver"** ve **"oluşturduğun nesneyi ne kadar süre kullan"**. İkincisine **yaşam süresi (lifetime)** denir. Üç seçenek var.

### Günlük hayattan: restoran

Bir restoranda üç farklı türde şey var:

- **Mutfak (Singleton):** Restoranda tek bir mutfak var. Restoran açıldığı andan kapandığı ana kadar bütün masalar aynı mutfağı kullanıyor.
- **Adisyon (Scoped):** Her masaya oturunca bir adisyon açılıyor. O masadaki herkes aynı adisyona yazdırıyor. Masa kalkınca adisyon kapanıyor, yeni gelen masaya yeni adisyon açılıyor.
- **Peçete (Transient):** Kim isterse her seferinde yeni bir peçete veriliyor. Aynı masadan iki kişi isterse iki ayrı peçete alıyorlar.

Web uygulamasında **masa = HTTP isteği**.

| Yaşam süresi | Ne zaman oluşturulur? | Kimler paylaşır? | Ne zaman yok edilir? |
| --- | --- | --- | --- |
| **Singleton** | İlk istendiğinde, bir kez | Uygulamadaki herkes, bütün istekler | Uygulama kapanınca |
| **Scoped** | Her HTTP isteğinde bir kez | O isteğin içindeki herkes | İstek bitince |
| **Transient** | Her istendiğinde yeniden | Kimse paylaşmaz | Onu oluşturan scope bitince |

### Kodda görelim

Her nesne oluşturulduğunda kendine yeni bir `Guid` alsın; aynı nesne mi farklı nesne mi, Guid'e bakarak anlayacağız.

```csharp
public class IslemKimligi
{
    public Guid Id { get; } = Guid.NewGuid();   // her yeni nesnede farklı
}

public class SingletonKimlik : IslemKimligi { }
public class ScopedKimlik : IslemKimligi { }
public class TransientKimlik : IslemKimligi { }

// Program.cs
builder.Services.AddSingleton<SingletonKimlik>();
builder.Services.AddScoped<ScopedKimlik>();
builder.Services.AddTransient<TransientKimlik>();
builder.Services.AddScoped<YardimciServis>();

// Aynı istekte başka bir servis de bu üçünü istiyor
public class YardimciServis(SingletonKimlik s, ScopedKimlik sc, TransientKimlik t)
{
    public object Kimlikler => new { s = s.Id, sc = sc.Id, t = t.Id };
}

// Endpoint: üçünü hem kendisi alıyor hem YardimciServis üzerinden alıyor
app.MapGet("/kimlikler", (SingletonKimlik s, ScopedKimlik sc, TransientKimlik t, YardimciServis y) =>
    new { endpoint = new { s = s.Id, sc = sc.Id, t = t.Id }, yardimci = y.Kimlikler });
```

İki kez istek atınca:

```text
1. istek
  endpoint : s = AAA   sc = BBB   t = CCC
  yardimci : s = AAA   sc = BBB   t = DDD   ← transient farklı, scoped aynı

2. istek
  endpoint : s = AAA   sc = EEE   t = FFF   ← singleton hâlâ aynı, scoped yeni
  yardimci : s = AAA   sc = EEE   t = GGG
```

- **Singleton (AAA):** İki istekte de, her yerde aynı nesne. Restoranın tek mutfağı.
- **Scoped (BBB → EEE):** Bir isteğin içinde aynı nesne, yeni istekte yeni nesne. Masanın adisyonu.
- **Transient (CCC, DDD, ...):** Her istendiği yerde yeni nesne. Peçete.

### Arka planda ne oluyor?

1. Uygulama açılınca container bir **root (kök) scope** kurar. Singleton nesneler burada saklanır ve uygulama boyunca yaşar.
2. Her HTTP isteği geldiğinde ASP.NET Core o istek için yeni bir **scope** açar (`HttpContext.RequestServices`). Scoped nesneler bu scope'un içinde bir kez oluşturulur ve orada saklanır. Aynı istekte tekrar istenirse saklanan nesne verilir.
3. Transient için hiçbir şey saklanmaz; her istendiğinde `new` yapılır.
4. İstek bitince scope dispose edilir. O scope'ta oluşturulmuş, `IDisposable` olan Scoped ve Transient nesnelerin `Dispose()` metotları otomatik çağrılır. DbContext'in bağlantısı da bu sayede istek sonunda kapanıyor.

### Hangisini ne zaman seçersin?

- **Scoped:** İstek boyunca durum tutan veya DbContext kullanan servisler: `DbContext` (`AddDbContext` varsayılan olarak Scoped kaydeder), repository'ler, iş servisleri, "isteği yapan kullanıcı" bilgisi. Gerçek projelerde iş servislerinin çoğu Scoped olur.
- **Singleton:** Pahalı oluşturulan veya uygulama boyunca paylaşılması gereken şeyler: bellek içi cache, ayarlar, `HttpClient` gibi bağlantı yöneten nesneler. **Thread-safe olmak zorunda**, çünkü aynı anda gelen bütün istekler aynı nesneyi kullanır. SOLID'deki `Interlocked` örneğini hatırla.
- **Transient:** Durum tutmayan, hafif, küçük yardımcılar. Örneğin bir fiyat formatlayıcı ya da hesaplayıcı.

### 🧪 Alıştırma

Kısa bir soru. Şu üç servis için hangi yaşam süresini seçersin, neden?

1. İsteği yapan kullanıcının bilgisini (Id, rol) token'dan okuyup tutan bir `AktifKullanici` servisi.
2. Ülke listesini veritabanından bir kez okuyup bellekte tutan bir `UlkeCache` servisi.
3. Bir fiyatı `"1.250,00 ₺"` formatına çeviren, hiçbir alanı olmayan bir `FiyatFormatlayici`.

<details>
<summary>Cevap</summary>

Üçü de doğru. Gerekçeleriyle birlikte:

1. **`AktifKullanici` → Scoped.** Her istek başka bir kullanıcıdan gelebilir; bilgi o isteğe ait olmalı. Bunu Singleton yapsaydın en tehlikeli hatayı yapmış olurdun: ilk giriş yapan kullanıcının bilgisi nesnede kalır ve sonraki **herkese** o kullanıcının Id'si ve rolü görünürdü. Bu bir güvenlik açığı olurdu. Transient da teknik olarak çalışırdı, ama aynı istekte her servis token'ı baştan okumak zorunda kalırdı. Scoped ile istek başına bir kez okunur.
2. **`UlkeCache` → Singleton.** Veri bütün kullanıcılar için aynı ve nadiren değişiyor; amacı zaten bir kez okuyup herkese vermek. Dikkat edilecek iki nokta var:
   - Liste yüklenirken aynı anda birden fazla istek gelebilir, o yüzden thread-safe olmalı (`Lazy<T>` gibi).
   - Veritabanından okumak için içine **DbContext alamazsın**. Neden alamadığın tam olarak bir sonraki parçanın konusu.
3. **`FiyatFormatlayici` → Transient.** Durum tutmayan, hafif bir yardımcı. Ayrıca bir alanı olmadığı için Singleton yapsan da sorun çıkmazdı; paylaşılacak bir durum olmadığı için thread-safe olmaya da gerek yok. İkisi de kabul edilir bir cevap.

Mülakatta işine yarayacak kural: **"Nesne bir isteğe ait bilgi tutuyorsa Scoped, herkese ortak bilgi tutuyorsa Singleton (ve thread-safe), hiç bilgi tutmuyorsa Transient ya da Singleton."**

</details>

### Ek: Transient ile Scoped farkı adım adım

##### Adım 1: "Her istendiğinde" ne demek?

Buradaki "istemek" HTTP isteği değil. Bir sınıfın **constructor'ında o servisi parametre olarak yazmak** demek. Container bir constructor'da `TransientServis` gördüğü her seferde yeni bir `new TransientServis()` yapar.

```csharp
builder.Services.AddTransient<Sepet>();

public class A(Sepet sepet) { }   // A için yeni bir Sepet oluşturuldu
public class B(Sepet sepet) { }   // B için başka bir Sepet oluşturuldu
```

Aynı HTTP isteğinde hem `A` hem `B` oluşturulsa bile ikisinin elinde **farklı** `Sepet` nesneleri olur.

##### Adım 2: Fark nerede hissediliyor?

Nesne içinde bir bilgi tutuyorsa fark hemen ortaya çıkar. Bir alışveriş sepeti düşün:

```csharp
public class Sepet
{
    public List<string> Urunler { get; } = new();
}

public class UrunEkleyici(Sepet sepet)
{
    public void Ekle() => sepet.Urunler.Add("Süt");
}

public class KasaServisi(Sepet sepet)
{
    public int UrunSayisi() => sepet.Urunler.Count;
}
```

Aynı istekte önce `UrunEkleyici.Ekle()`, sonra `KasaServisi.UrunSayisi()` çağrılıyor.

**`AddScoped<Sepet>()` ile:**
İkisi de **aynı** sepeti alır. Ekleyici süt koyar, kasa sepete bakar ve `1` görür.

**`AddTransient<Sepet>()` ile:**
İkisi **ayrı** sepetler alır. Ekleyici kendi sepetine süt koyar; kasa ise kendi boş sepetine bakar ve `0` görür.

Market örneğiyle: Scoped'da sen ve eşin aynı arabayı itiyorsunuz; sen süt koyuyorsun, eşin de arabada sütü görüyor. Transient'ta girişte her birinize ayrı bir araba veriliyor; senin koyduğun sütü eşin kendi arabasında göremiyor.

##### Adım 3: O zaman Transient neden var?

Çünkü bazı servislerin **hiç bilgi tutmasına gerek yok**, sadece bir iş yapıp sonucu döndürüyorlar:

```csharp
public class FiyatFormatlayici
{
    public string Formatla(decimal fiyat) => fiyat.ToString("N2") + " ₺";
}
```

Bu sınıfın içinde saklanan hiçbir şey yok. Her servise ayrı bir tane verilse de, hepsine aynısı verilse de sonuç değişmez. Böyle servislerde Transient "kimseyle paylaşma, her isteyene taze bir tane ver" demek; en basit ve en güvenli seçenek.

Kısacası:
- **Bilgiyi aynı istekteki servislerin paylaşması gerekiyorsa → Scoped** (aynı sepet).
- **Her servisin kendi temiz nesnesi olsun, kimse kimseyle paylaşmasın → Transient** (herkese ayrı sepet).

### 🧪 Alıştırma

Yukarıdaki `Sepet`'i **Transient** kaydettik. Aynı istekte `UrunEkleyici` iki kez `Ekle()` çağırırsa, sonra `KasaServisi.UrunSayisi()` kaç döner? Peki `UrunEkleyici` kendi sepetinde kaç ürün görür?

<details>
<summary>Cevap</summary>

Doğru, mantık bu: herkes kendi sepetini görür. Sayılarla cevap:

- **`KasaServisi.UrunSayisi()` → 0.** Kasanın sepetine kimse bir şey koymadı.
- **`UrunEkleyici`'nin sepeti → 2.** İki `Ekle()` çağrısı da aynı sepete gitti.

İkinci cevaptaki ince nokta şu: Transient "**her metot çağrısında** yeni nesne" demek değil, "**her enjekte edildiğinde** yeni nesne" demek. `UrunEkleyici` oluşturulurken constructor'ına bir sepet verildi ve o sepet `UrunEkleyici` nesnesi yaşadıkça onunla kalıyor. `Ekle()`'yi kaç kez çağırırsan çağır, hep aynı sepete ekleniyor.

```text
Container: UrunEkleyici lazım → new Sepet() (#1) → UrunEkleyici(#1)
Container: KasaServisi lazım  → new Sepet() (#2) → KasaServisi(#2)

Ekle()  → #1'e süt     (#1: 1 ürün)
Ekle()  → #1'e süt     (#1: 2 ürün)
UrunSayisi() → #2'ye bakar → 0
```

Yani yaşam süresi, **container'ın nesneyi ne zaman yeniden oluşturacağını** belirliyor. Nesneyi aldıktan sonra o nesneyi nasıl kullandığını değiştirmiyor.

</details>

#### "İstemek" = constructor parametresi

`UrunSayisi()` hiçbir sepet açmıyor. Sepet ondan çok önce, `KasaServisi`'nin **kendisi** oluşturulurken açıldı:

```csharp
public class KasaServisi(Sepet sepet)   // ← sepet BURADA, KasaServisi doğarken veriliyor
{
    public int UrunSayisi() => sepet.Urunler.Count;   // burada yeni sepet yok, elindekine bakıyor
}
```

Container şu sırayla çalışıyor:

1. Birine `KasaServisi` lazım oldu.
2. Container constructor'a bakıyor ve "bana bir `Sepet` lazım" yazısını görüyor.
3. `Sepet` Transient kayıtlı → `new Sepet()` yapıyor (boş, yepyeni).
4. `new KasaServisi(oSepet)` yapıyor.

`UrunEkleyici` için de aynı adımlar ayrıca yaşanıyor ve o da kendi yeni sepetini alıyor. İki sınıf doğarken ellerine ayrı sepetler tutuşturuluyor; sonra metotlarını kaç kez çağırırsan çağır, hep o ilk aldıkları sepeti kullanıyorlar.

Bu yüzden:
- **Transient:** Constructor'da her görüldüğü yerde yeni nesne → iki sınıf, iki sepet.
- **Scoped:** Aynı istek içinde, constructor'da kaç yerde görülürse görülsün aynı nesne → iki sınıf, tek sepet.

### 💡 Mülakat notu: Servis yaşam süreleri

- **Singleton:** Uygulama boyunca tek nesne, ilk istendiğinde oluşturulur, uygulama kapanınca yok edilir. Bütün istekler paylaştığı için thread-safe olmalı. Cache, ayarlar, `HttpClient` gibi bağlantı yöneten nesneler.
- **Scoped:** Her HTTP isteği için bir nesne; aynı istekte onu isteyen herkes aynı nesneyi alır, istek bitince dispose edilir. DbContext, repository'ler, iş servisleri, aktif kullanıcı bilgisi.
- **Transient:** Her enjekte edildiği yerde yeni nesne. Durum tutmayan hafif yardımcılar.
- "İstemek" constructor parametresi demektir; yaşam süresi container'ın nesneyi ne zaman yeniden oluşturacağını belirler.
- Arka planda: root scope Singleton'ları tutar, her istek için bir scope açılır (`HttpContext.RequestServices`), istek bitince scope dispose edilir.
- Kural: İsteğe ait bilgi → Scoped; herkese ortak bilgi → Singleton (thread-safe); hiç bilgi yok → Transient ya da Singleton.

## 2. parça: Captive dependency (tutsak bağımlılık)

İki adımda gideceğiz: önce sorun, sonra çözüm.

### Adım 1: Sorun ne?

Az önceki kuralı hatırla: **Bir nesne constructor'ında aldığı şeyi, kendisi yaşadığı sürece elinde tutar.**

Singleton nesne uygulama boyunca **bir kez** oluşturulur ve uygulama kapanana kadar yaşar. O zaman constructor'ında aldığı her şey de onunla birlikte uygulama kapanana kadar yaşar. Bu nesne Scoped olsa bile.

```csharp
builder.Services.AddDbContext<AppDbContext>();      // Scoped
builder.Services.AddSingleton<UlkeCache>();         // Singleton

public class UlkeCache(AppDbContext db)             // ← Scoped bir şeyi constructor'dan alıyor
{
    public List<Ulke> Getir() => db.Ulkeler.ToList();
}
```

Container'ın yaptığı:

1. İlk istekte biri `UlkeCache` istiyor. Container `new AppDbContext()` ve ardından `new UlkeCache(oDbContext)` yapıyor.
2. `UlkeCache` Singleton olduğu için saklanıyor. **İçindeki DbContext de onunla birlikte saklanıyor.**
3. İkinci, üçüncü, bininci istek geliyor. Hepsi aynı `UlkeCache`'i, dolayısıyla **aynı DbContext'i** alıyor.

Scoped olması gereken DbContext, Singleton'ın içine **hapsolmuş** oldu. Adı buradan geliyor: *captive* yani tutsak.

### Günlük hayattan

Restorana dön. Mutfak (Singleton) açılış günü bir masanın adisyonunu (Scoped) alıp duvara çivilemiş. Artık gelen **her** masanın siparişi o tek adisyona yazılıyor. Hesap karışıyor, adisyon hiç kapanmıyor ve sürekli büyüyor.

### DbContext için bu neden kötü?

- **Thread-safe değil.** Aynı anda gelen iki istek aynı DbContext'i kullanırsa şu hata alınır: `A second operation was started on this context instance before a previous operation completed`. Ya da daha kötüsü, veri sessizce bozulur.
- **Change Tracker sürekli büyür.** Okunan her nesne takip ediliyor ve DbContext hiç dispose edilmediği için bellek şişer (memory leak).
- **Bayat veri.** Takip edilen nesneler önbellekte kaldığı için veritabanında değişen kayıtlar güncel görünmeyebilir.
- **Bağlantı hiç kapanmaz.** İstek sonundaki dispose hiç gelmez.

### Kural

Bir servis, **kendisinden daha kısa yaşayan** bir servise constructor'dan bağımlı olmamalı:

| Bu servis... | ...şunları constructor'dan alabilir |
| --- | --- |
| Singleton | Sadece Singleton |
| Scoped | Singleton, Scoped, Transient |
| Transient | Hepsi |

Bir not: Singleton'ın içine **Transient** almak da aynı sorunu yaratır. Transient nesne bir kez oluşturulur ve Singleton'la birlikte sonsuza kadar yaşar. DbContext kadar tehlikeli olmayabilir ama mantık aynı.

### .NET seni uyarıyor mu?

Kısmen. **Development** ortamında ASP.NET Core *scope validation* özelliğini açar ve uygulama ilk istekte ya da açılışta şu hatayı verir:

```text
Cannot consume scoped service 'AppDbContext' from singleton 'UlkeCache'.
```

**Production**'da bu kontrol varsayılan olarak kapalıdır (performans için). Yani hatayı geliştirirken görmezden gelip canlıya çıkarsan uyarı almazsın, sadece yukarıdaki sorunları yaşarsın.

### 🧪 Alıştırma

Bir `BildirimServisi`'ni `AddSingleton` ile kaydettin ve constructor'ında `IKullaniciRepository` (Scoped, içinde DbContext var) alıyor. Uygulama Development'ta hata veriyor. Bir arkadaşın "`BildirimServisi`'ni de Scoped yapalım, hata gider" diyor. Bu geçerli bir çözüm mü? Hangi durumda olmaz?

<details>
<summary>Cevap</summary>

Doğru, çoğu durumda en doğru çözüm bu. `BildirimServisi`'nin uygulama boyunca tek olması için bir sebep yoksa Scoped yapmak hem hatayı çözer hem de daha doğru bir tasarımdır. Terimi biraz düzeltelim: "scope içine scope" değil, **"Scoped bir servis, başka bir Scoped servise bağımlı olabilir"**. İkisi de aynı isteğin scope'unda doğar ve istek bitince birlikte ölür.

**Hangi durumda olmaz?** Servisin **gerçekten Singleton olması gerektiğinde**:

1. **Paylaşılan bir durum tutuyorsa.** `UlkeCache` örneği: Scoped yaparsan her istekte yeni bir cache oluşur ve liste her istekte yeniden veritabanından okunur. Cache'in anlamı kalmaz.
2. **Onu kullanan şey zaten Singleton ise.** En sık karşına çıkacak örnek: **`BackgroundService`**. Hosted service'ler container'a Singleton olarak eklenir; uygulama açılınca bir kez oluşturulur ve sürekli çalışır. İçinde DbContext kullanman gerekir ama onu da Scoped yapamazsın.

</details>

### Adım 2: Çözüm, ihtiyaç olduğunda scope açmak

Fikir şu: Scoped servisi constructor'dan alıp sonsuza kadar elinde tutma. **Her ihtiyaç duyduğunda kısa ömürlü bir scope aç, servisi oradan al, işin bitince scope'u kapat.**

Restoran örneğiyle: Mutfak her sipariş için adisyonu çiviyle duvara asmıyor; her sipariş için yeni bir adisyon açıyor, sipariş bitince kapatıyor.

Bunun için constructor'dan DbContext yerine **`IServiceScopeFactory`** alırsın. Bu servis Singleton'dır, dolayısıyla Singleton bir servisin içine güvenle alınabilir:

```csharp
public class UlkeCache(IServiceScopeFactory scopeFactory)   // DbContext değil, scope fabrikası
{
    private List<Ulke>? _ulkeler;
    private readonly SemaphoreSlim _kilit = new(1, 1);

    public async Task<List<Ulke>> GetirAsync()
    {
        if (_ulkeler is not null) return _ulkeler;

        await _kilit.WaitAsync();          // aynı anda iki istek yüklemeye kalkmasın
        try
        {
            if (_ulkeler is null)
            {
                using var scope = scopeFactory.CreateScope();                           // 1. adisyonu aç
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();     // 2. yeni DbContext
                _ulkeler = await db.Ulkeler.AsNoTracking().ToListAsync();              // 3. kullan
            }                                                                          // 4. using biter → scope ve DbContext dispose
        }
        finally { _kilit.Release(); }

        return _ulkeler;
    }
}
```

`BackgroundService` için de kalıp aynı:

```csharp
public class SiparisTemizleyici(IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using (var scope = scopeFactory.CreateScope())            // her turda yeni scope
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                // eski siparişleri temizle...
                await db.SaveChangesAsync(ct);
            }                                                         // tur bitti → DbContext dispose
            await Task.Delay(TimeSpan.FromMinutes(5), ct);
        }
    }
}
```

Her turda temiz bir DbContext oluşuyor: Change Tracker şişmiyor, bağlantı kapanıyor, veri bayat kalmıyor.

**Alternatif:** Sadece DbContext lazımsa EF Core'un **`IDbContextFactory<AppDbContext>`** servisini kullanabilirsin (`AddDbContextFactory` ile kaydedilir). `await using var db = await factory.CreateDbContextAsync();` yazarsın. Factory konusunda adını geçirmiştik.

### Özet

**Captive dependency:** Uzun yaşayan bir servisin (Singleton), daha kısa yaşaması gereken bir servisi (Scoped/Transient) constructor'dan alıp hapsetmesidir. DbContext'te thread-safety hataları, bellek şişmesi ve bayat veri yaratır. Development'ta scope validation bunu yakalar, Production'da yakalamaz.

**Çözümler:**
1. Servisin Singleton olması gerekmiyorsa onu Scoped yapmak.
2. Gerçekten Singleton olmalıysa (cache, `BackgroundService`), `IServiceScopeFactory` ile ihtiyaç anında scope açmak ya da `IDbContextFactory` kullanmak.

### 🧪 Alıştırma

Yukarıdaki `SiparisTemizleyici`'de `using (var scope = ...)` satırını `while` döngüsünün **dışına**, en başa taşırsak ne olur? Kod yine çalışır mı, sorun ne olur?

<details>
<summary>Cevap</summary>

Bu sefer cevap ters. Scope erken kapanmaz, tam tersine **çok geç kapanır**.

`using` bloğu, süslü parantezinin içindeki her şey bitince dispose eder. Dışarı taşıyınca `while` döngüsü bloğun **içine** girer:

```csharp
using (var scope = scopeFactory.CreateScope())      // açılış: uygulama başlarken
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    while (!ct.IsCancellationRequested)             // döngü using'in İÇİNDE
    {
        // temizlik...
        await db.SaveChangesAsync(ct);
        await Task.Delay(TimeSpan.FromMinutes(5), ct);
    }
}                                                   // dispose: ancak döngü bitince = uygulama kapanınca
```

Kod çalışır, hata da vermez. Ama dispose ancak uygulama kapanınca olur, yani **tek bir DbContext günlerce yaşar.** Bu, captive dependency sorununun aynısı, sadece kendi elimizle yaratılmış hali:

- Change Tracker her turda biraz daha şişer.
- Takip edilen nesneler önbellekte kaldığı için bayat veri okunabilir.
- Bir turda `SaveChanges` hata verirse, kaydedilemeyen değişiklikler context'te kalır ve sonraki her turda tekrar tekrar kaydedilmeye çalışılır.

Kural: **Scope'un ömrü = bir iş birimi.** Arka plan işinde bir iş birimi "bir tur"dur; scope her turun başında açılmalı, sonunda kapanmalı.

</details>

### Ek: SemaphoreSlim hatırlatması

##### SemaphoreSlim: kısa hatırlatma

Thread konusunda görmüştük. Bir **kapı görevlisi** gibi düşün: içeride kaç kişilik yer olduğunu biliyor.

```csharp
private readonly SemaphoreSlim _kilit = new(1, 1);   // içeride 1 kişilik yer var

await _kilit.WaitAsync();   // yer varsa gir; yoksa thread'i bloklamadan sıranı bekle
try
{
    // aynı anda sadece 1 kişi burada
}
finally
{
    _kilit.Release();       // çıkarken yeri bırak, sıradaki girsin (finally: hata olsa da bırakılsın)
}
```

`UlkeCache`'te neden kullandık?
- **`lock` olmazdı,** çünkü `lock` bloğunun içinde `await` yazamazsın ve biz içeride `await db.Ulkeler.ToListAsync()` çağırıyoruz. `SemaphoreSlim`'in `WaitAsync`'i ise async kodla çalışıyor.
- **İçerideki ikinci `if`:** İlk istekler aynı anda gelirse, ikisi de ilk `if`'i "liste yok" diye geçip kapıda bekler. İlki listeyi yükler ve çıkar. İkincisi içeri girdiğinde tekrar bakar, listeyi dolu görür ve veritabanına bir daha gitmez. Bu, Singleton'daki double-checked locking'in aynısı.

`new(3, 3)` deseydin içeride aynı anda 3 kişiye yer olurdu. Bu da "aynı anda en fazla 3 dış API çağrısı yap" gibi paralelliği sınırlamak için kullanılır.

###### Parametreler ne demek?

`new SemaphoreSlim(baslangicSayisi, maksimumSayi)`:

- **1. sayı (`initialCount`):** Başlangıçta **kaç yer boş**. Yani ilk anda kaç kişi beklemeden içeri girebilir.
- **2. sayı (`maxCount`):** Yer sayısı **en fazla kaça çıkabilir**. `Release()` çağrıları sayıyı bunun üstüne çıkaramaz.

Kapı görevlisi benzetmesiyle: 1. sayı açılışta kapıda hazır duran bilet sayısı, 2. sayı da salonun gerçek kapasitesi.

Nasıl çalıştığı:
- `WaitAsync()` → bilet varsa birini alır ve sayıyı 1 azaltır. Bilet yoksa biri bırakana kadar bekler.
- `Release()` → bileti geri verir ve sayıyı 1 artırır.

```csharp
var s = new SemaphoreSlim(3, 3);   // 3 bilet hazır, kapasite 3
// 1. kişi WaitAsync → 2 bilet kaldı
// 2. kişi WaitAsync → 1
// 3. kişi WaitAsync → 0
// 4. kişi WaitAsync → bekliyor...
// 1. kişi Release   → 1 bilet, 4. kişi giriyor
```

Neden iki ayrı sayı var? Çünkü her zaman aynı olmak zorunda değiller:

- **`new(1, 1)`:** Bir bilet var, kapasite bir. Aynı anda tek kişi girer. Kilit gibi kullanım (`UlkeCache`'teki gibi).
- **`new(3, 3)`:** Aynı anda en fazla 3 kişi girer. Paralelliği sınırlamak için kullanılır.
- **`new(0, 1)`:** Başlangıçta **hiç bilet yok**, kapı kapalı. Gelen herkes bekler, ta ki başka bir yer `Release()` deyip kapıyı açana kadar. "Şu iş bitince haber ver, o zamana kadar bekle" gibi bir sinyal olarak kullanılır.

Maksimum sayının bir de koruma görevi var. Bir hata yüzünden `Release()` fazladan çağrılırsa, sayı kapasitenin üstüne çıkmak yerine `SemaphoreFullException` fırlatılır. Hatayı hemen görürsün. Sadece `new SemaphoreSlim(3)` yazarsan bir üst sınır olmaz: fazladan çağrılan her `Release()` sessizce bir bilet daha ekler ve "en fazla 3" garantin farkında olmadan bozulur.

### 💡 Mülakat notu: Captive dependency

Uzun yaşayan bir servisin (Singleton) daha kısa yaşaması gereken bir servisi (Scoped/Transient) constructor'dan alıp hapsetmesidir. DbContext'te thread-safety hatalarına, şişen Change Tracker'a ve bayat veriye yol açar. Kural: Bir servis kendisinden kısa yaşayana constructor'dan bağımlı olmamalı. Development'ta scope validation hatayı yakalar, Production'da yakalamaz. Çözüm: Servis Singleton olmak zorunda değilse Scoped yapmak; zorundaysa (`UlkeCache`, `BackgroundService`) `IServiceScopeFactory` ile iş birimi başına scope açmak ya da `IDbContextFactory` kullanmak. Scope'un ömrü bir iş birimidir (bir tur, bir mesaj).

## 3. parça: Request pipeline ve middleware

Küçük adımlarla gideceğiz.

### Adım 1: Pipeline nedir?

Bir HTTP isteği uygulamaya geldiğinde doğrudan controller'a gitmez. Önce sırayla dizilmiş bir dizi bileşenden geçer: hata yakalama, HTTPS yönlendirme, kimlik doğrulama, yetki kontrolü gibi. Bu bileşenlerin her birine **middleware**, hepsinin oluşturduğu hatta da **request pipeline** denir.

#### Günlük hayattan: plaza

Bir plazadaki bir müdürle görüşmeye gidiyorsun:

1. **Güvenlik:** Kimliğine bakıyor. Kimliğin yoksa seni oradan geri çeviriyor, içeri giremiyorsun.
2. **Resepsiyon:** Adını deftere yazıyor, randevunu kontrol ediyor.
3. **Kat sekreteri:** Müdürün müsait olup olmadığına bakıyor.
4. **Müdür:** Asıl işi yapıyor ve cevabını veriyor.

Çıkarken **aynı kişilerden ters sırayla** geçiyorsun: sekreter, resepsiyon (çıkış saatini yazıyor), güvenlik.

Kodda müdür = **endpoint** (controller action ya da minimal API). Ondan önceki her görevli = **bir middleware**. İstek gelirken sırayla içeri doğru, cevap dönerken ters sırayla dışarı doğru ilerliyor.

#### Kodda

Her middleware iki şey alır: **`context`** (isteğin ve cevabın tüm bilgisi, yani `HttpContext`) ve **`next`** (sıradaki görevli).

```csharp
var app = builder.Build();

app.Use(async (context, next) =>
{
    Console.WriteLine("A: istek geldi");
    await next(context);                 // sıradakine geçir
    Console.WriteLine("A: cevap dönüyor");
});

app.Use(async (context, next) =>
{
    Console.WriteLine("B: istek geldi");
    await next(context);
    Console.WriteLine("B: cevap dönüyor");
});

app.MapGet("/", () =>
{
    Console.WriteLine("Endpoint çalıştı");
    return "Merhaba";
});

app.Run();
```

`/` adresine istek atınca konsol:

```text
A: istek geldi
B: istek geldi
Endpoint çalıştı
B: cevap dönüyor
A: cevap dönüyor
```

- `await next(context)`'ten **önceki** kod, istek gelirken çalışır.
- `await next(context)`'ten **sonraki** kod, cevap dönerken çalışır.

Bu yapı tanıdık gelmeli: **Decorator**'daki zincirin aynısı. Her katman işini yapıp içindekini çağırıyor ve sen sadece en dıştakini çağırıyorsun.

#### Arka planda ne oluyor?

1. Uygulama açılırken `app.Use(...)` ile eklediğin her middleware bir listeye yazılır.
2. `app.Run()`'dan önce ASP.NET Core bu listeyi **sondan başa doğru** birbirine bağlar: B'nin `next`'i endpoint olur, A'nın `next`'i B olur. Sonuçta tek bir fonksiyon ortaya çıkar (`RequestDelegate`, yani `Func<HttpContext, Task>`). Bu fonksiyon çağrılınca bütün zincir çalışır.
3. Web sunucusu (**Kestrel**) bir istek aldığında o istek için bir `HttpContext` nesnesi oluşturur ve zincirin ilk halkasını, yani A'yı çağırır. Gerisi kendiliğinden ilerler.

Bu zincir uygulama açılırken **bir kez** kurulur. İstek başına yeniden kurulmaz.

### 🧪 Alıştırma

Yukarıdaki kodda **B**, `await next(context);` satırını hiç çağırmasaydı (yerine `await context.Response.WriteAsync("Yasak");` yazsaydı) konsolda ne görürdük? Plaza örneğinde bu kime benziyor?

<details>
<summary>Cevap</summary>

#### `context.Response.WriteAsync("Yasak")` ne demek?

`context` bu isteğe ait her şeyi taşıyan nesne (`HttpContext`). İçinde iki ana parça var:

- **`context.Request`:** Gelen istek. Adres, header'lar, body, token.
- **`context.Response`:** Geri dönecek cevap. Status code, header'lar, body.

`context.Response.WriteAsync("Yasak")` şu anlama geliyor: **"cevabın gövdesine `Yasak` yaz."** İsteği atan taraf (tarayıcı, Postman) ekranda `Yasak` görür. Normalde bunu endpoint'teki `return "Merhaba";` satırı yapıyor; burada middleware kendisi yapıyor.

Gerçek kodda yanına genelde bir status code da eklenir:

```csharp
context.Response.StatusCode = 403;            // Forbidden
await context.Response.WriteAsync("Yasak");
```

#### Konsolda ne görürüz?

```csharp
app.Use(async (context, next) =>
{
    Console.WriteLine("B: istek geldi");
    await context.Response.WriteAsync("Yasak");   // next yerine bu
    Console.WriteLine("B: cevap dönüyor");        // bu satır hâlâ burada, çalışır
});
```

Bu durumda doğru çıktı:

```text
A: istek geldi
B: istek geldi
B: cevap dönüyor      ← çalışır: B kendi kodunu sonuna kadar çalıştırır
A: cevap dönüyor
```

**Atlanan tek şey endpoint.** B kendi kodunu baştan sona normal şekilde çalıştırır. Sadece sıradakini çağırmadığı için zincirde B'den **sonra gelenler** (bu örnekte endpoint) hiç çalışmaz.

Karışıklığın sebebi şu: `next`'ten önceki ve sonraki kodu "geliş" ve "dönüş" diye adlandırmıştım. Ama bunlar sadece normal C# satırları. `next` çağrılmadığında da metot yukarıdan aşağı çalışmaya devam ediyor. `next` bir "duvar" değil; sadece **"sıradakini çağır ve o bitene kadar bekle"** demek.

Cevap da tarayıcıya **döner**. İstemci ekranda `Yasak` görür. B bitince akış A'ya geri döner, A da bitince ASP.NET Core `Response`'ta biriken cevabı istemciye gönderir.

Adım adım:

```text
1. A çalışır      → "A: istek geldi" → next → B'yi çağırır, B'nin bitmesini bekler
2. B çalışır      → "B: istek geldi"
                  → Response'a "Yasak" yazar
                  → "B: cevap dönüyor"
                  → B biter (endpoint hiç çağrılmadı)
3. A devam eder   → "A: cevap dönüyor" → A biter
4. ASP.NET Core   → Response'taki "Yasak" istemciye gider
```

Short-circuit'in anlamı: "benden sonrakiler çalışmasın, cevabı ben verdim." Middleware'in kendi kodunun yarıda kesilmesi değil.

Buna **short-circuit (kısa devre)** denir. Middleware isteği kendisi cevaplar ve zinciri orada keser. Gerçek örnekler:

- **Authentication/Authorization:** Token yoksa ya da geçersizse `401`, yetki yoksa `403` döner; controller hiç çalışmaz.
- **Rate limiting:** Limit aşıldıysa `429 Too Many Requests` döner.
- **Static files:** İstenen bir `.css` ya da `.png` dosyasıysa dosyayı kendisi verir; endpoint'e gerek kalmaz.

</details>

### Ek: Short-circuit kararını kim veriyor?

Kararı **sen veriyorsun, düz bir `if` ile.** Arkada özel bir mekanizma yok. Middleware bir koşulu kontrol eder: koşul sağlanıyorsa `next`'i çağırır, sağlanmıyorsa cevabı kendisi yazar ve `return` ile çıkar.

##### Örnek: API anahtarı kontrolü

Her isteğin header'ında `X-Api-Key: gizli123` olmalı, yoksa içeri girilmemeli:

```csharp
app.Use(async (context, next) =>
{
    // 1. İstekten bilgiyi oku
    var anahtar = context.Request.Headers["X-Api-Key"].ToString();

    // 2. Karar ver
    if (anahtar != "gizli123")
    {
        context.Response.StatusCode = 401;                    // Unauthorized
        await context.Response.WriteAsync("Geçersiz API anahtarı");
        return;                                               // next'e hiç ulaşmadan çık → short-circuit
    }

    // 3. Sorun yoksa sıradakine geçir
    await next(context);
});
```

Plaza örneğiyle: Güvenlik görevlisi kimliğine bakıyor (**oku**), kimliğin geçerli mi diye düşünüyor (**if**). Geçersizse seni geri çeviriyor (**cevap yaz + return**), geçerliyse içeri alıyor (**next**).

Burada `return` önemli. Bu satırı yazmazsan kod aşağı devam eder ve `next`'i de çağırır. Hem "Geçersiz" yazılmış olur hem de endpoint çalışır. Short-circuit'i yapan şey, **`next`'e ulaşmadan metottan çıkmak.**

##### Hazır middleware'ler de aynısını yapıyor

`app.UseAuthorization()` da içeride aynı mantıkla çalışıyor, sadece koşulu daha akıllı:

```csharp
// Basitleştirilmiş fikir
if (endpoint'te [Authorize] var && context.User giriş yapmamış)
{
    context.Response.StatusCode = 401;   // kimsin bilmiyorum
    return;
}
if (endpoint'te [Authorize(Roles = "Admin")] var && kullanıcı Admin değil)
{
    context.Response.StatusCode = 403;   // seni tanıyorum ama yetkin yok
    return;
}
await next(context);
```

Rate limiting de aynı: "Bu IP son dakikada 100 istekten fazla attı mı?" Attıysa `429` yazıp `return`, atmadıysa `next`.

Yani her middleware'in kararı kendi `if`'inde. Middleware kullanmak da aslında şu: **"Her istekte çalışması gereken bir kontrolü, her endpoint'e tek tek yazmak yerine bir kez, zincirin başına koymak."**

### Ek: Bu kod Program.cs'te nereye yazılır?

Bu kodu **`Program.cs`**'e yazıyorsun. `builder.Build()` ile `app.Run()` arasına. Dosyanın tamamı şöyle görünür:

```csharp
// Program.cs

var builder = WebApplication.CreateBuilder(args);

// ── 1. BÖLÜM: Servis kayıtları (DI) ─────────────────────
builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>();
builder.Services.AddScoped<ISiparisServisi, SiparisServisi>();

var app = builder.Build();   // ← container burada kuruluyor

// ── 2. BÖLÜM: Pipeline (middleware'ler, YUKARIDAN AŞAĞI SIRAYLA) ──
app.UseHttpsRedirection();

app.Use(async (context, next) =>          // ← bizim API anahtarı middleware'imiz
{
    var anahtar = context.Request.Headers["X-Api-Key"].ToString();
    if (anahtar != "gizli123")
    {
        context.Response.StatusCode = 401;
        await context.Response.WriteAsync("Geçersiz API anahtarı");
        return;
    }
    await next(context);
});

app.UseAuthentication();
app.UseAuthorization();

// ── 3. BÖLÜM: Endpoint'ler ─────────────────────────────
app.MapControllers();
app.MapGet("/", () => "Merhaba");

app.Run();   // ← uygulama başlıyor, istekleri dinliyor
```

Üç bölümü ayır:

1. **`Build()`'den önce:** `builder.Services...` satırları. "Hangi servis var, ömrü ne?" Önceki iki parçada konuştuğumuz yer.
2. **`Build()` ile endpoint'ler arası:** `app.Use...` satırları. **Pipeline burası.** İstek bu satırların yazıldığı sırayla içeri girer.
3. **Endpoint'ler:** `MapControllers`, `MapGet`. Zincirin en sonundaki "müdür".

### 🧪 Alıştırma

Yukarıdaki API anahtarı middleware'ini `app.MapGet(...)` satırlarının **altına**, yani endpoint tanımlarından sonra yazsaydın ne olurdu sence? (Bu, bir sonraki adımın konusuna, sıralamaya bağlanıyor. Tahmin etmen yeterli.)

<details>
<summary>Cevap</summary>

Mantıklı bir tahmin ama cevap şaşırtıcı: **middleware yine çalışır.** Çünkü `MapGet` pipeline'a bir adım eklemiyor.

#### `Map...` aslında ne yapıyor?

`app.MapGet("/", ...)` bu satırda hiçbir şeyi çalıştırmıyor. Sadece bir **adres tablosuna kayıt** ekliyor: "`GET /` gelirse şu fonksiyonu çalıştır." DI'daki `AddScoped` kaydına benziyor; kural yazılıyor ama işletilmiyor.

Endpoint'leri işleten middleware'leri (`UseRouting` ve `UseEndpoints`) .NET 6'dan beri `WebApplication` **kendisi ekliyor:** `UseRouting`'i pipeline'ın başına, `UseEndpoints`'i **en sonuna**. Sen yazmasan da arka planda pipeline şöyle kuruluyor:

```text
[UseRouting]         ← otomatik: "bu istek hangi endpoint'e gidecek?" diye bakar
app.UseHttpsRedirection()
app.UseAuthentication()
app.UseAuthorization()
app.Use(API anahtarı)   ← MapGet'in altına yazsan bile buraya düşer
[UseEndpoints]       ← otomatik: en sonda, eşleşen endpoint'i çalıştırır
```

Yani `app.Use...` satırlarını `Map...` satırlarından önce ya da sonra yazman fark etmiyor. Okunabilirlik açısından endpoint'leri en alta yazmak bir **gelenek**, zorunluluk değil.

Senin tahminin eski yöntemde doğruydu. .NET 5 ve öncesindeki `Startup.cs` yapısında `app.UseEndpoints(...)`'i elle yazıyordun. Onun altına eklenen bir middleware, eşleşen endpoint'ler için **hiç çalışmazdı**, çünkü endpoint cevabı verip zinciri orada bitirirdi. Eski projelerde karşına çıkabilir.

#### Peki sıra nerede önemli?

**`Use...` satırlarının kendi aralarındaki sırada.** Örneğin:

- `UseAuthorization`'ı `UseAuthentication`'dan **önce** yazarsan, yetki kontrolü kullanıcının kim olduğu henüz bilinmeden yapılır ve giriş yapmış kullanıcılar bile `401` alır.
- Hata yakalayan middleware en başta değilse, ondan önce gelen middleware'lerdeki hataları yakalayamaz.

</details>

### Adım 2: `Use`, `Run`, `Map` ve middleware sırası

#### Üç yöntem

**`Use`:** Bildiğimiz middleware. İşini yapar ve isterse `next` ile sıradakine geçer, istemezse short-circuit yapar.

```csharp
app.Use(async (context, next) =>
{
    // ...
    await next(context);
});
```

**`Run`:** Zinciri **bitiren** middleware. Elinde `next` parametresi bile yok. Her zaman cevabı kendisi verir; ondan sonra yazılan hiçbir şey çalışmaz.

```csharp
app.Run(async context =>
{
    await context.Response.WriteAsync("Buradan öteye geçilmez");
});

app.Use(...);   // HİÇ ÇALIŞMAZ: Run zinciri bitirdi
```

Plaza örneğinde `Run` koridorun sonundaki son oda. Arkasında başka kapı yok. Gerçek projede neredeyse hiç elle yazmazsın; endpoint'ler bu rolü üstleniyor. Mülakatta "`Use` ile `Run` farkı ne?" diye sorulursa: **`Use` sıradakini çağırabilir, `Run` zinciri sonlandırır.**

**`Map` (dallanma):** İsteğin **adresine göre** pipeline'ı ikiye ayırır. Örneğin `/admin` ile başlayan istekler ayrı bir kola girer:

```csharp
app.Map("/admin", adminKolu =>
{
    adminKolu.Use(/* sadece admin isteklerinde çalışan kontrol */);
    adminKolu.Run(async ctx => await ctx.Response.WriteAsync("Admin paneli"));
});
```

Adı karışmasın: Bu `Map`, endpoint tanımlayan `MapGet`/`MapPost` ile aynı şey değil. İçine `Use`/`Run` alan bu versiyon nadir kullanılır, bilmen yeterli.

#### Doğru sıra

Microsoft'un önerdiği sıra ve her birinin neden orada olduğu:

```csharp
app.UseExceptionHandler("/error");   // 1. En dışta: arkasındaki HER ŞEYİN hatasını yakalar
app.UseHttpsRedirection();           // 2. HTTP ile geleni en baştan HTTPS'e çevir
app.UseStaticFiles();                // 3. .css/.png gibi dosyalar: kimlik kontrolüne gerek yoksa erkenden ver, short-circuit
// UseRouting (otomatik)             // 4. Hangi endpoint'e gidileceği belirlenir
app.UseCors();                       // 5. Tarayıcıdan başka domain'den gelen istekler
app.UseAuthentication();             // 6. "Kimsin?" → context.User doldurulur
app.UseAuthorization();              // 7. "Yetkin var mı?" → context.User'a bakar
app.UseRateLimiter();                // 8. İstek limiti (kullanıcıya göre limit yapılacaksa auth'tan sonra)
app.UseMiddleware<KendiMiddleware>();// 9. Kullanıcı bilgisine ihtiyaç duyan kendi middleware'lerin
app.MapControllers();                // 10. Endpoint'ler
```

Sıranın üç mantığı var:

1. **Koruyucu olan dışta.** Exception handler zincirin en başında olmalı ki içerideki herkesi sarsın. Decorator'daki dış katman gibi.
2. **Bilgiyi üreten, kullanandan önce.** Authentication `context.User`'ı doldurur, authorization onu okur. Ters sırada okunacak bir şey olmaz.
3. **Ucuz ve ret edecek olan erkende.** Statik dosya ya da geçersiz istek, pahalı işlemlere (veritabanı, iş mantığı) ulaşmadan geri dönsün.

### 🧪 Alıştırma

Her isteği `"Kullanıcı: {context.User.Identity?.Name} → {context.Request.Path}"` şeklinde loglayan bir middleware yazdın ve onu `app.UseAuthentication()`'ın **önüne** koydun. Giriş yapmış bir kullanıcı istek attığında logda ne görürsün? Neden?

<details>
<summary>Cevap</summary>

Doğru. Sıra yüzünden `context.User` henüz boş ve logda `Kullanıcı:  → /siparisler` gibi isimsiz bir satır görürsün. Kullanıcı aslında giriş yapmış ama token henüz okunmadı.

Bir ayrıntı daha: Log satırını aynı middleware'de `await next(context);` satırının **altına** yazsaydın, isim **dolu** gelirdi. `next` çalışırken içerideki authentication da çalışır ve `context.User`'ı doldurur. Akış middleware'ine geri döndüğünde bilgi artık oradadır. Gidişte boş, dönüşte dolu. Ama doğru çözüm, middleware'i authentication'dan sonraya koymak.

</details>

### Adım 3: Middleware'i ayrı bir sınıf olarak yazmak

Gerçek projede middleware'leri `Program.cs`'e lambda olarak yazmazsın; ayrı bir sınıf yaparsın. Bir middleware sınıfının iki kuralı var:

1. Constructor'da **`RequestDelegate next`** alır. Bu, sıradaki halkadır.
2. **`InvokeAsync(HttpContext context)`** adında bir metodu olur. Her istekte bu metot çalışır.

```csharp
public class IstekSuresiMiddleware(RequestDelegate next, ILogger<IstekSuresiMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var sure = Stopwatch.StartNew();

        await next(context);                 // sıradakine geçir

        sure.Stop();
        logger.LogInformation("{Yol} {Kod} {Sure}ms",
            context.Request.Path, context.Response.StatusCode, sure.ElapsedMilliseconds);
    }
}

// Program.cs
app.UseMiddleware<IstekSuresiMiddleware>();
```

Lambda versiyonuyla tamamen aynı mantık, sadece kendi dosyasında duruyor. Böylece test edilebiliyor ve `Program.cs` temiz kalıyor.

#### Önemli tuzak: DI ve yaşam süresi

Bu kısım bugünkü 2. parçaya bağlanıyor. **Middleware sınıfı uygulama açılırken bir kez oluşturulur.** Pipeline bir kez kurulduğu için middleware fiilen **Singleton** gibi davranır.

O zaman constructor'ına Scoped bir servis koyarsan ne olur? **Captive dependency.**

```csharp
// YANLIŞ: DbContext constructor'da → bütün isteklerde aynı DbContext
public class DenetimMiddleware(RequestDelegate next, AppDbContext db) { ... }
```

Çözüm basit: Scoped servisleri **`InvokeAsync`'in parametresi** olarak iste. ASP.NET Core bu parametreleri her istekte, o isteğin scope'undan doldurur:

```csharp
public class DenetimMiddleware(RequestDelegate next)        // constructor: sadece Singleton'lar
{
    public async Task InvokeAsync(HttpContext context, AppDbContext db)   // Scoped: her istekte taze
    {
        await next(context);
        db.DenetimKayitlari.Add(new DenetimKaydi(context.Request.Path, context.Response.StatusCode));
        await db.SaveChangesAsync();
    }
}
```

Kural: **Middleware constructor'ına Singleton servisler (`ILogger`, `IOptions`), `InvokeAsync` parametresine Scoped servisler (`DbContext`, repository'ler).**

(Bir de `IMiddleware` interface'ini uygulayan bir yöntem var. O middleware DI'a kaydedilir ve kendi yaşam süresini seçebilir. Varlığını bilmen yeterli; yaygın olan yukarıdaki yöntem.)

### 🧪 Alıştırma

`IstekSuresiMiddleware`'in constructor'ındaki `ILogger<IstekSuresiMiddleware>` neden sorun çıkarmıyor da `AppDbContext` çıkarıyor?

<details>
<summary>Cevap</summary>

Cevabın doğru. Middleware bir kez oluşturulup Singleton gibi yaşadığı için constructor'daki DbContext tutsak kalır. `ILogger` ise zaten Singleton olarak kayıtlı; Singleton'ın içinde Singleton olduğu için ömürleri eşit, sorun yok.

</details>

### Ek: RequestDelegate: interface değil, delegate

`IRequestDelegate` değil, `RequestDelegate`. Başında `I` yok, çünkü interface değil, bir **delegate**.

ASP.NET Core'un içinde tek satırla tanımlı:

```csharp
public delegate Task RequestDelegate(HttpContext context);
```

C# konusunda gördüğümüz delegate'i hatırla: **bir metodu değişken gibi tutan tip.** Bu tanım şunu söylüyor: "`HttpContext` alıp `Task` döndüren herhangi bir metot `RequestDelegate` olabilir." Kendi delegate'imizi yazmadan önce gördüğümüz `Func<HttpContext, Task>` ile tamamen aynı imza; sadece ASP.NET Core ona anlamlı bir isim vermiş.

`next` da tam olarak bu: zincirdeki bir sonraki halkanın metodunu tutan bir değişken. `await next(context)` yazdığında o metodu çağırmış oluyorsun.

İsimlendirme kuralı:
- **`I` ile başlayan** → interface: `ILogger`, `IServiceScopeFactory`, `IMiddleware`.
- **`I` olmadan** → sınıf, record ya da delegate: `HttpContext`, `RequestDelegate`.

`I`'lı bir şey hatırlıyorsan büyük ihtimalle bir önceki mesajın sonunda adını geçirdiğim **`IMiddleware`** ya da `Program.cs`'te pipeline'ı kuran `IApplicationBuilder`'dır. İkisi de gerçekten interface.

### Ek: Delegate tipi tanımlamak (`public delegate ...`)

O satırı biz yazmadık. **ASP.NET Core'un kendi kaynak kodunda** yazıyor. Microsoft bir kez tanımlamış, biz sadece kullanıyoruz. Tıpkı `HttpContext` sınıfını onlar yazıp bizim kullanmamız gibi.

Asıl karışıklık şurada sanırım: `delegate` ile başlayan satır bir **değişken** oluşturmuyor, **yeni bir tip tanımlıyor.** `class` yazmaya benziyor.

##### Class ile karşılaştıralım

```csharp
// 1. TİP TANIMI: "Araba diye bir şey var, şöyle bir yapısı var"
public class Araba
{
    public string Marka { get; set; }
}

// 2. O TİPTE DEĞİŞKEN: "elimde bir araba var"
Araba benimArabam = new Araba { Marka = "Fiat" };
```

Delegate'te de aynı iki adım var:

```csharp
// 1. TİP TANIMI: "Islem diye bir tip var: iki int alıp int döndüren METOTLARI tutar"
public delegate int Islem(int a, int b);

// 2. O TİPTE DEĞİŞKENLER: her biri bir metot tutuyor
Islem topla = (a, b) => a + b;
Islem carp  = (a, b) => a * b;

Console.WriteLine(topla(3, 4));   // 7
Console.WriteLine(carp(3, 4));    // 12
```

`public delegate int Islem(int a, int b);` satırı şunu söylüyor: **"`Islem` tipindeki bir değişkene, iki `int` alıp `int` döndüren herhangi bir metot konabilir."** Bir metodun "kalıbını" tarif ediyor. Kalıba uyan her metot o değişkene girebilir.

##### RequestDelegate'e dönersek

```csharp
// ASP.NET Core'un kaynak kodunda, Microsoft yazmış (1. adım: tip tanımı)
public delegate Task RequestDelegate(HttpContext context);
```

Anlamı: "`RequestDelegate` tipindeki bir değişkene, `HttpContext` alıp `Task` döndüren herhangi bir metot konabilir."

Biz sadece 2. adımı yapıyoruz, yani o tipte değişkenler kullanıyoruz:

```csharp
RequestDelegate endpoint = async ctx => { ... };      // değişken
public class BMiddleware(RequestDelegate next) { }    // parametre (o da bir değişken)
```

##### Neden `Func` varken ayrı bir tip tanımlamışlar?

`Func<HttpContext, Task>` ile aynı imzaya sahip. Ama `RequestDelegate` adı ne işe yaradığını anlatıyor: "bu, bir isteği işleyen metot." Kodu okuyan biri `Func<HttpContext, Task>` görünce düşünmek zorunda kalır, `RequestDelegate` görünce hemen anlar. Ayrıca .NET'te `Func` gelmeden önce yazılmış birçok API, kendi delegate tiplerini bu şekilde tanımlıyordu.

Günlük kodda kendi delegate tipini nadiren tanımlarsın, genelde hazır `Func`/`Action` yeterli olur. Ama framework'lerde `RequestDelegate` gibi isimli delegate'ler sık karşına çıkar.

### Ek: Pipeline'ı delegate'lerle elle kurmak

##### Adım 1: Delegate = metodu tutan değişken

Normal bir değişken bir **değer** tutar: `int sayi = 5;`
Delegate tipindeki bir değişken ise bir **metot** tutar. Değişkeni çağırınca içindeki metot çalışır.

Günlük hayattan: Telefon rehberindeki bir kayıt. Rehberde "Annem" diye bir kayıt tutuyorsun; o kayıt kişinin kendisi değil, ona ulaşmanın yolu. Kayda basınca (çağırınca) annen açıyor.

```csharp
Func<int, int> ikiKati = x => x * 2;   // ikiKati değişkeni bir METOT tutuyor
Console.WriteLine(ikiKati(5));          // değişkeni çağır → içindeki metot çalışır → 10
```

##### Adım 2: RequestDelegate de aynı şey

`RequestDelegate` sadece özel bir isim verilmiş bir delegate tipi. Şu anlama geliyor: **"`HttpContext` alan ve `Task` döndüren bir metodu tutan değişken."**

```csharp
RequestDelegate selamla = async context =>
{
    await context.Response.WriteAsync("Merhaba");
};

await selamla(context);   // içindeki metot çalışır
```

##### Adım 3: Pipeline'ı ASP.NET Core olmadan elle kuralım

`next`'in ne olduğu burada tam olarak oturacak. Üç tane değişken yazıyorum; her biri bir metot tutuyor:

```csharp
// 1. Zincirin sonu: endpoint
RequestDelegate endpoint = async ctx =>
{
    Console.WriteLine("Endpoint çalıştı");
};

// 2. B: içinde endpoint DEĞİŞKENİNİ çağırıyor
RequestDelegate b = async ctx =>
{
    Console.WriteLine("B önce");
    await endpoint(ctx);              // ← B'nin "next"i = endpoint
    Console.WriteLine("B sonra");
};

// 3. A: içinde b DEĞİŞKENİNİ çağırıyor
RequestDelegate a = async ctx =>
{
    Console.WriteLine("A önce");
    await b(ctx);                     // ← A'nın "next"i = b
    Console.WriteLine("A sonra");
};

// İstek geldi: sadece en dıştakini çağır
await a(context);
```

Çıktı, ilk örnektekinin aynısı:

```text
A önce
B önce
Endpoint çalıştı
B sonra
A sonra
```

**Pipeline bundan ibaret:** Birbirini çağıran delegate'ler. `endpoint`'i sona koyup sondan başa doğru dizdik. ASP.NET Core da açılışta tam olarak bunu yapıyor, sadece otomatik olarak.

##### Adım 4: Sınıfla yazınca `next` nereden geliyor?

Middleware sınıfında `next` değişkeninin adı farklı ama görevi aynı:

```csharp
public class BMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        Console.WriteLine("B önce");
        await next(ctx);              // next = sıradaki halkayı tutan değişken
        Console.WriteLine("B sonra");
    }
}
```

ASP.NET Core açılışta arka planda kabaca şunu yapıyor:

```csharp
var bNesnesi = new BMiddleware(next: endpoint);   // B'ye "senden sonra endpoint var" diyor
RequestDelegate b = bNesnesi.InvokeAsync;         // B'nin metodunu bir değişkene koyuyor
// sonra A'yı oluştururken next olarak bu b'yi veriyor...
```

Yani `next`, **constructor'da verilen ve sıradaki halkanın metodunu tutan bir değişken.** `await next(ctx)` = "rehberdeki sıradaki kişiyi ara."

### 💡 Mülakat notu: Request pipeline ve middleware

**Request pipeline**, gelen isteğin sırayla geçtiği middleware zinciridir. Her middleware `HttpContext` ve `next` alır. `next`'ten önceki kod istek gelirken, sonraki kod cevap dönerken çalışır (Decorator mantığı). Bir middleware `next`'i çağırmayıp cevabı kendisi yazarsa **short-circuit** olur; kararı genelde basit bir `if` verir (auth `401`/`403`, rate limit `429`, statik dosya).

- `Use` sıradakini çağırabilir, `Run` zinciri bitirir, `Map` adrese göre dallandırır.
- **Sıra önemlidir:** exception handler en dışta; authentication, authorization'dan önce; kullanıcı bilgisine ihtiyaç duyan middleware'ler bunlardan sonra.
- `Map...` endpoint'leri bir tabloya kaydeder. `UseRouting` ve `UseEndpoints` .NET 6+'da otomatik eklenir.
- Middleware sınıfı uygulama açılınca bir kez oluşturulur (Singleton gibi). Scoped servisler constructor'dan değil, `InvokeAsync` parametresinden alınır.

## 4. parça: Middleware ile filter farkı

İkisi de "isteğin önüne ve arkasına kod koymak" için var, bu yüzden karıştırılıyor. Asıl fark, **nerede çalıştıkları ve neyi gördükleri.**

### Günlük hayattan

Plazaya dönelim:

- **Middleware = binanın girişindeki görevliler** (güvenlik, resepsiyon). Binaya giren **herkesi** görürler: müdüre gelen de, kargocu da, tuvaleti soran da. Ama kimin hangi dosya için geldiğini bilmezler. Sadece kimliğe ve hangi kata gittiğine bakabilirler.
- **Filter = müdürün odasının kapısındaki asistan.** Sadece **o müdüre** gelenleri görür. Ama çok daha fazlasını bilir: hangi toplantı, hangi dosya, elinde hangi evraklar var, görüşme sonucunda müdür ne karar verdi.

### Kodda fark

**Middleware** ASP.NET Core pipeline'ında çalışır. Elinde sadece `HttpContext` var: adres, header'lar, ham body.

**Filter** MVC'nin (controller'ların) içinde çalışır. Routing hangi controller ve action'ın çalışacağını seçtikten **sonra** devreye girer. Bu yüzden elinde daha zengin bilgi var:

```csharp
public class SureOlcFilter(ILogger<SureOlcFilter> logger) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Action'dan ÖNCE: hangi action, hangi parametrelerle?
        var action = context.ActionDescriptor.DisplayName;     // "SiparisController.Getir"
        var argumanlar = context.ActionArguments;              // { "id": 42 }  ← model binding'den sonra, hazır nesneler
        var sure = Stopwatch.StartNew();

        var sonuc = await next();                              // action çalışır (middleware'deki next gibi)

        // Action'dan SONRA: sonuç ne oldu?
        logger.LogInformation("{Action} {Sure}ms, hata: {Hata}",
            action, sure.ElapsedMilliseconds, sonuc.Exception is not null);
    }
}
```

Şekli middleware'e çok benziyor: önce kod, `next`, sonra kod. Fark, `context`'in içinde **action'a özel bilgiler** olması. Middleware `id`'yi ancak URL metnini parçalayarak bulabilir; filter ise onu model binding'den geçmiş, hazır bir `int` olarak görür.

Short-circuit filter'da da var: `next()`'i çağırmak yerine `context.Result`'a bir sonuç atarsın.

```csharp
if ((int)context.ActionArguments["id"]! <= 0)
{
    context.Result = new BadRequestObjectResult("Id pozitif olmalı");   // action hiç çalışmaz
    return;
}
```

### Kayıt: bütün controller'lara ya da birine

```csharp
// Bütün controller'lara
builder.Services.AddControllers(o => o.Filters.Add<SureOlcFilter>());

// Sadece birine (attribute olarak)
[ServiceFilter(typeof(SureOlcFilter))]
public class SiparisController : ControllerBase { ... }
```

Middleware her istekte çalışır. Filter'ı ise istersen sadece belirli controller'lara ya da action'lara takabilirsin. Bu da önemli bir fark.

### Filter türleri ve sırası

```text
İstek → [middleware'ler] → routing → 
   1. Authorization filter   → yetki yoksa burada durur ([Authorize] aslında bir filter)
   2. Resource filter        → model binding'den önce/sonra (ör. cache)
      (model binding: JSON → C# nesnesi)
   3. Action filter          → action'dan hemen önce/sonra; parametreler ve ModelState hazır
      → ACTION ÇALIŞIR
   4. Exception filter       → action/filter içinde hata olursa
   5. Result filter          → sonuç JSON'a çevrilmeden önce/sonra
```

En çok yazacağın: **action filter**. Diğerlerinin adını ve sırasını bilmen yeterli. `[ApiController]`'ın geçersiz modelde otomatik `400` dönmesi de arkada bir action filter ile yapılıyor.

Minimal API'de controller olmadığı için MVC filter'ları çalışmaz; onların yerine **endpoint filter** (`IEndpointFilter`, `.AddEndpointFilter(...)`) var. Mantık aynı.

### Hangisini ne zaman?

| | Middleware | Filter |
| --- | --- | --- |
| Nerede çalışır? | Bütün pipeline, **her istek** (statik dosya, minimal API dahil) | Sadece MVC içinde, routing'den sonra |
| Ne görür? | `HttpContext` (ham istek/cevap) | Action, parametreler, `ModelState`, sonuç, attribute'lar |
| Kapsam | Global | Global, controller ya da action bazında |
| Tipik kullanım | Exception handling, loglama/korelasyon ID, CORS, auth, rate limit | Action'a özel doğrulama, denetim kaydı, sonuç dönüştürme, belirli action'lara cache |

Kısa kural: **"Her istekte, action'dan bağımsız → middleware. Action'ın bilgisine ihtiyaç var ya da sadece bazı endpoint'lerde → filter."**

### Ek: En sade haliyle: zaman çizelgesi

##### Adım 1: Zaman çizelgesi

Bir istek geldiğinde sırası şöyle:

```text
İstek: GET /siparisler/42
   │
   ├─ MIDDLEWARE'LER çalışır       ← henüz "bu istek hangi metoda gidecek" bilinmiyor
   │
   ├─ Routing: "/siparisler/42" → SiparisController.Getir(int id) metodu seçilir
   ├─ Model binding: "42" yazısı → int id = 42
   │
   ├─ FILTER'LAR çalışır           ← artık metot da, parametre de belli
   │
   └─ SiparisController.Getir(42) çalışır
```

- **Middleware** yolun başında. Metot daha seçilmemiş.
- **Filter** yolun sonunda, metodun hemen kapısında. Metot seçilmiş, parametreler hazır.

##### Adım 2: Aynı istekte ikisi neyi görüyor?

İstek: `GET /siparisler/42`

**Middleware'in gördüğü:**
```text
Adres  : "/siparisler/42"     ← sadece bir yazı
Metot  : GET
Header : Authorization: Bearer ...
```
Bu isteğin `SiparisController`'a gideceğini bilmiyor. `42`'nin bir sipariş numarası olduğunu da bilmiyor; onun için `42` sadece adresin içindeki bir yazı parçası.

**Filter'ın gördüğü:**
```text
Çalışacak metot : SiparisController.Getir
Parametreler    : id = 42 (int)
Kullanıcı       : Ahmet
(metottan sonra) Sonuç: 200 OK, sipariş bilgisi
```

Kargo şirketiyle düşünelim:
- **Middleware = depo girişindeki tarayıcı.** Her paketin üstündeki barkoda bakar: nereden geldi, ağırlığı ne kadar. Bunu **her pakete** yapar. Ama paketin içinde ne olduğunu bilmez.
- **Filter = teslimattan önce paketi açıp kontrol eden görevli.** Sadece **belli** paketlere bakar, ama içeriği görür: "Bu sipariş gerçekten bu müşterinin mi?"

##### Adım 3: Ne zaman hangisi?

- **İşin içerik bilgisine ihtiyacı yoksa ve her istekte yapılacaksa → middleware.**
  Örnekler: her isteği loglamak, hata yakalamak, her cevaba bir header eklemek.
- **İşin hangi metodun çalıştığını ya da parametreleri bilmesi gerekiyorsa veya sadece bazı controller'larda yapılacaksa → filter.**
  Örnekler: `siparisId`'nin bu kullanıcıya ait olup olmadığını kontrol etmek, sadece `SiparisController`'daki işlemlere denetim kaydı yazmak.

### 🧪 Alıştırma

Şu iki ihtiyaç için hangisini seçersin?

1. Her isteğe benzersiz bir `X-Correlation-Id` header'ı eklenip loglara yazılacak.
2. Sadece `SiparisController`'daki action'larda, gelen `siparisId` parametresiyle çağrılan siparişin, isteği yapan kullanıcıya ait olup olmadığı kontrol edilecek.

<details>
<summary>Cevap</summary>

#### 1. iş: Correlation ID → middleware

```csharp
public class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)            // ← elinde sadece HttpContext
    {
        var id = Guid.NewGuid().ToString();
        context.Response.Headers["X-Correlation-Id"] = id;       // her cevaba header ekle
        await next(context);
    }
}

// Program.cs
app.UseMiddleware<CorrelationIdMiddleware>();                    // ← pipeline'a eklenir, HER istek
```

İçeriğe ihtiyacı yok; temiz ve kısa.

#### 2. iş: Sipariş sahibi kontrolü, önce middleware ile deneyelim

```csharp
public class SiparisSahibiMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        // 1. Bu istek sipariş isteği mi? Adresi yazı olarak kontrol etmem lazım
        var yol = context.Request.Path.Value;                     // "/siparisler/42"
        if (yol is null || !yol.StartsWith("/siparisler/"))
        {
            await next(context);
            return;
        }

        // 2. Id'yi yazının içinden kendim ayıklamam lazım
        var parca = yol.Split('/')[2];                            // "42" ... ya "/siparisler/42/kalemler" ise?
        if (!int.TryParse(parca, out var siparisId))              // yazıyı int'e kendim çevirmeliyim
        {
            await next(context);
            return;
        }

        // 3. Asıl kontrol
        var kullaniciId = context.User.FindFirst("sub")?.Value;
        var sahibiMi = await db.Siparisler.AnyAsync(s => s.Id == siparisId && s.KullaniciId == kullaniciId);
        if (!sahibiMi)
        {
            context.Response.StatusCode = 403;
            return;
        }

        await next(context);
    }
}
```

Sorunlar:
- **Her istekte çalışıyor.** `/urunler`, `/kategoriler` gibi alakasız isteklerde bile adres kontrolü yapılıyor.
- **Adresi yazı olarak parçalıyorsun.** Adres yapısı değişirse (`/api/v2/siparisler/42`) kod bozuluyor.
- **`42`'yi kendin int'e çeviriyorsun.** ASP.NET Core bunu model binding'de zaten yapacaktı.

#### Aynı iş, filter ile

```csharp
public class SiparisSahibiFilter(AppDbContext db) : IAsyncActionFilter   // ← action filter interface'i
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Parametre zaten hazır: adını söyle, al
        if (context.ActionArguments.TryGetValue("siparisId", out var deger) && deger is int siparisId)
        {
            var kullaniciId = context.HttpContext.User.FindFirst("sub")?.Value;
            var sahibiMi = await db.Siparisler.AnyAsync(s => s.Id == siparisId && s.KullaniciId == kullaniciId);
            if (!sahibiMi)
            {
                context.Result = new ForbidResult();     // short-circuit: action çalışmaz
                return;
            }
        }

        await next();                                    // action çalışır
    }
}

// Program.cs
builder.Services.AddScoped<SiparisSahibiFilter>();

// Sadece istenen controller'a takılır
[ServiceFilter(typeof(SiparisSahibiFilter))]
public class SiparisController : ControllerBase
{
    [HttpGet("siparisler/{siparisId}")]
    public IActionResult Getir(int siparisId) { ... }
}
```

Adres parçalamak yok, int'e çevirmek yok, "bu sipariş isteği mi?" kontrolü yok. Filter zaten sadece `SiparisController`'da çalışıyor ve `siparisId`'yi hazır bir `int` olarak alıyor.

#### Kodda farklar

| | Middleware | Filter |
| --- | --- | --- |
| Yazılışı | `InvokeAsync(HttpContext context)` | `IAsyncActionFilter` → `OnActionExecutionAsync(ActionExecutingContext context, ...)` |
| Eldeki bilgi | `context` = `HttpContext` (ham istek) | `context` = `ActionExecutingContext`: `ActionArguments` (hazır parametreler), `ActionDescriptor` (hangi metot), `ModelState`, ayrıca `context.HttpContext` |
| Sıradakine geçmek | `await next(context)` | `await next()` |
| Short-circuit | `context.Response.StatusCode = 403; return;` | `context.Result = new ForbidResult(); return;` |
| Nereye eklenir? | `app.UseMiddleware<...>()` → her istek | Bütün controller'lara `AddControllers(o => o.Filters.Add<...>())`, ya da tek bir controller/action'a `[ServiceFilter(...)]` |

İskelet aynı: önce kod, `next`, sonra kod. Farkı yaratan, `context`'in tipi. Filter'ınki, middleware'inkinin **üstüne** action bilgilerinin eklenmiş hali. Filter'ın içinden `context.HttpContext` ile middleware'in gördüğü her şeye de ulaşabilirsin.

</details>

### Ek: Gerçek projelerde filter nerede kullanılıyor?

Filter'lar kullanılıyor, ama **sipariş sahibi kontrolü için genelde başka yöntemler tercih ediliyor.** Örneği middleware ile filter'ın farkını göstermek için seçtim. Gerçek projelerde durum şöyle:

##### Sahiplik kontrolü gerçekte nasıl yapılır?

**1. En yaygın yöntem: sorguya kullanıcıyı eklemek.** Kontrol ayrıca yapılmaz, doğrudan sorgunun içine konur:

```csharp
public async Task<SiparisDto?> GetirAsync(int siparisId)
{
    return await db.Siparisler
        .Where(s => s.Id == siparisId && s.KullaniciId == aktifKullanici.Id)   // sadece kendi siparişi
        .Select(s => new SiparisDto(s.Id, s.Tutar))
        .FirstOrDefaultAsync();      // başkasınınsa null → controller 404 döner
}
```

Ek kod yok, ek veritabanı sorgusu yok. Başkasının siparişini isteyen "böyle bir sipariş yok" cevabı alıyor; bu da sipariş numaralarının var olup olmadığını dışarıya sızdırmamak açısından güvenli.

**2. Daha resmi yöntem: resource-based authorization.** ASP.NET Core'un yetkilendirme sistemiyle (`IAuthorizationService` + `AuthorizationHandler`). Kurallar karmaşıksa kullanılır: "sahibi görebilir, admin de görebilir, mağaza çalışanı sadece kendi mağazasının siparişini görebilir" gibi. 11. konuda (kimlik doğrulama ve yetkilendirme) göreceğiz.

##### Filter'lar gerçekte nerede kullanılıyor?

Farkında olmadan zaten kullanıyorsun:

- **`[Authorize]`** → bir authorization filter.
- **`[ApiController]`'ın geçersiz modelde otomatik `400` dönmesi** → bir action filter.
- **`[ResponseCache]`** → bir filter.

Elle yazılanlar daha çok şunlar:
- Belirli controller'lara özel **denetim kaydı (audit log)**: "kim, hangi kaydı, ne zaman değiştirdi."
- **Transaction filter**: action başarılıysa commit, hata olursa rollback.
- Eski projelerde **exception filter** ile hata yakalama. Yeni projelerde bunun yerine middleware (`IExceptionHandler`) kullanılıyor; 9. parçada göreceğiz.

Bir not daha: CQRS/MediatR kullanan projelerde (10. konu), filter'ların yaptığı birçok işi **pipeline behavior**'lar üstleniyor: validation, loglama, transaction. Mantık aynı (önce kod, `next`, sonra kod), sadece controller yerine handler'ın etrafında çalışıyor.

##### Middleware gerçekte nerede kullanılıyor?

Çok daha sık:
- Global hata yakalama
- İstek loglama (Serilog'un `UseSerilogRequestLogging()`)
- Correlation ID
- Hazır olanlar: authentication, CORS, rate limiting

Mülakatta "filter kullandın mı?" diye sorulursa, `[Authorize]` ve `[ApiController]` validasyonunun arkada filter olduğunu söylemek ve bir audit log ya da transaction filter örneği vermek yeterli.

### 💡 Mülakat notu: Middleware ile filter farkı

Middleware ASP.NET Core pipeline'ında, routing'den bağımsız olarak **her istekte** çalışır ve sadece `HttpContext`'i görür. Filter MVC'nin içinde, action seçildikten sonra çalışır; action'ı, hazır parametreleri (`ActionArguments`), `ModelState`'i ve sonucu görür, global ya da controller/action bazında takılabilir. Filter sırası: authorization → resource → (model binding) → action → exception → result. `[Authorize]` ve `[ApiController]`'ın otomatik 400'ü filter'dır. Minimal API'de endpoint filter (`IEndpointFilter`) kullanılır. Kural: Her istekte ve içerikten bağımsız → middleware; action bilgisi gerekiyorsa ya da sadece bazı endpoint'lerde → filter.

## 5. parça: Routing, controller ve minimal API

### Adım 1: Routing nedir?

**Gelen isteğin adresine ve HTTP metoduna bakıp hangi kodun çalışacağına karar vermek.**

Günlük hayattan: Bir plazanın girişindeki **kat tabelası**. "Muhasebe → 3. kat, İnsan Kaynakları → 5. kat." Sen gideceğin birimin adını biliyorsun, tabela seni doğru odaya yönlendiriyor. Routing de bir tablo: `GET /siparisler/42` → "şu metot çalışsın."

Önemli olan, eşleşmenin **adres + HTTP metodu** ikilisiyle yapılması. Aynı adres farklı metotlarla farklı yerlere gidebilir:

```text
GET    /siparisler/42   → siparişi getir
PUT    /siparisler/42   → siparişi güncelle
DELETE /siparisler/42   → siparişi sil
```

#### Route şablonu ve parametreler

```text
/siparisler/{id}          → {id} bir parametre: /siparisler/42 → id = "42"
/siparisler/{id:int}      → kısıt: sadece sayı kabul eder; /siparisler/abc eşleşmez → 404
/urunler/{kategori?}      → ? isteğe bağlı: /urunler ve /urunler/kitap ikisi de eşleşir
```

`{id:int}` gibi kısıtlar **doğrulama için değil**, eşleştirme için kullanılır. Amaç, `/siparisler/42` ile `/siparisler/bekleyenler` gibi iki adresi birbirinden ayırabilmek. "Id pozitif olmalı" gibi kurallar validation'ın işi; o da bir sonraki parçanın konusu.

Arka planda: 3. parçada gördüğümüz `UseRouting` middleware'i bu tabloya bakıp eşleşen endpoint'i seçer ve `HttpContext`'e yazar. Pipeline'ın sonundaki `UseEndpoints` da o endpoint'i çalıştırır. Aradaki middleware'ler (örneğin authorization) "hangi endpoint seçildi, üstünde `[Authorize]` var mı?" bilgisini bu sayede görebiliyor.

### Adım 2: Controller ile yazmak

Klasik yöntem. Endpoint'ler bir sınıfta toplanır, route'lar attribute'larla verilir (**attribute routing**):

```csharp
[ApiController]
[Route("api/[controller]")]              // [controller] → sınıf adından "Controller" atılır: api/siparisler
public class SiparislerController(ISiparisServisi servis) : ControllerBase
{
    [HttpGet("{id:int}")]                // GET api/siparisler/42
    public async Task<ActionResult<SiparisDto>> Getir(int id)
    {
        var siparis = await servis.GetirAsync(id);
        return siparis is null ? NotFound() : Ok(siparis);
    }

    [HttpPost]                           // POST api/siparisler
    public async Task<ActionResult<SiparisDto>> Olustur(SiparisOlusturIstegi istek)
    {
        var siparis = await servis.OlusturAsync(istek);
        return CreatedAtAction(nameof(Getir), new { id = siparis.Id }, siparis);   // 201 + Location header
    }
}

// Program.cs
builder.Services.AddControllers();
app.MapControllers();
```

- **`ControllerBase`:** API controller'ları için temel sınıf. `Ok()`, `NotFound()`, `BadRequest()` gibi yardımcı metotlar buradan gelir. (`Controller` sınıfı ise bir de View desteği ekler; MVC sayfaları içindir.)
- **`[ApiController]`:** API'ye özel davranışları açar: model geçersizse otomatik `400`, body parametresini otomatik `[FromBody]` kabul etme, attribute routing'i zorunlu kılma.
- **`ActionResult<T>`:** Hem `SiparisDto` hem de `NotFound()` gibi bir sonuç döndürebilmeyi sağlar.

### Adım 3: Minimal API ile yazmak

.NET 6 ile geldi. Sınıf yok, endpoint doğrudan bir lambda:

```csharp
var siparisler = app.MapGroup("/api/siparisler");        // ortak ön ek

siparisler.MapGet("/{id:int}", async (int id, ISiparisServisi servis) =>
{
    var siparis = await servis.GetirAsync(id);
    return siparis is null ? Results.NotFound() : Results.Ok(siparis);
});

siparisler.MapPost("/", async (SiparisOlusturIstegi istek, ISiparisServisi servis) =>
{
    var siparis = await servis.OlusturAsync(istek);
    return Results.Created($"/api/siparisler/{siparis.Id}", siparis);
});
```

Lambda'nın parametrelerine dikkat et: `id` route'tan, `istek` body'den, `servis` DI container'dan geliyor. ASP.NET Core parametrenin tipine ve adına bakıp nereden doldurulacağına kendisi karar veriyor.

### Hangisini ne zaman?

| | Controller | Minimal API |
| --- | --- | --- |
| Yapı | Sınıf + attribute'lar | `Program.cs`'te ya da extension metotlarda lambda'lar |
| Kod miktarı | Daha fazla | Daha az |
| Filter | MVC filter'ları | Endpoint filter (`AddEndpointFilter`) |
| Performans | İyi | Biraz daha hızlı (MVC katmanı yok) |
| Nerede yaygın? | Mevcut projelerin çoğu, büyük ekipler | Yeni projeler, mikroservisler, küçük API'ler |

İkisi de üretimde kullanılıyor. Minimal API büyüdükçe dağılmasın diye endpoint'ler genelde gruplara ve extension metotlara ayrılır (`app.MapSiparisEndpoints();`). Bir junior olarak karşılaşacağın kod tabanlarının çoğu hâlâ controller'lı. Ama ikisini de okuyabilmen ve "minimal API daha az kodla, MVC katmanı olmadan endpoint tanımlamak" diyebilmen yeterli.

### 🧪 Alıştırma

Bir controller'da şu iki action var:

```csharp
[HttpGet("{id}")]            public IActionResult Getir(int id) { ... }
[HttpGet("bekleyenler")]     public IActionResult Bekleyenler() { ... }
```

`GET api/siparisler/bekleyenler` isteği hangisine gider? `{id}`'yi `{id:int}` yaparsan bir şey değişir mi?

<details>
<summary>Cevap</summary>

**1. Neden `bekleyenler`'e gidiyor?** Routing, adresle **birebir aynı yazılmış** bir parçayı (`bekleyenler`), her şeyi kabul eden bir parametreye (`{id}`) tercih eder. "En özel olan kazanır" kuralı. Bu yüzden action'ları kodda hangi sırayla yazdığın fark etmez.

**2. `{id:int}` ne değiştirir?** Bu istek için bir şey değişmez. Fark, hiçbir action'a uymayan bir adreste ortaya çıkar. Mesela `GET api/siparisler/abc`:

- **Kısıt yoksa:** `abc` için `{id}` eşleşir ve `Getir` seçilir. Ama `"abc"` bir `int`'e çevrilemez; `[ApiController]` model hatası verip **400 Bad Request** döner ("adres doğru ama değer hatalı").
- **`{id:int}` varsa:** `abc` sayı olmadığı için `Getir` hiç eşleşmez ve **404 Not Found** döner ("böyle bir adres yok").

Kısıt, routing tablosunu netleştirir: "Bu kalıba sadece sayılar uyar." İleride `siparisler/{durum}` gibi başka bir route eklersen ikisi karışmaz.

</details>

### 💡 Mülakat notu: Routing, controller ve minimal API

Routing, isteğin adresine ve HTTP metoduna bakıp endpoint seçer; şablonda parametre (`{id}`), kısıt (`{id:int}`) ve isteğe bağlı parça (`{kategori?}`) olur, birebir yazılmış parça parametreden önceliklidir. Kısıtlar eşleştirme içindir, doğrulama için değil. Controller: `ControllerBase` + attribute routing; `[ApiController]` otomatik 400 ve body binding sağlar, `ActionResult<T>` veri ya da `NotFound()` gibi sonuç döndürür, `CreatedAtAction` 201 + Location verir. Minimal API: .NET 6+'da lambda ile endpoint, `MapGroup` ile gruplama; daha az kod, biraz daha hızlı. Mevcut projelerin çoğu controller'lı.

### Ek: Action, endpoint ve IActionResult

**Action** = controller içindeki, bir HTTP isteğini karşılayan **public metot.**

```csharp
[ApiController]
[Route("api/siparisler")]
public class SiparislerController : ControllerBase     // controller: ilgili action'ları toplayan sınıf
{
    [HttpGet("{id:int}")]                              // GET api/siparisler/42 gelirse...
    public IActionResult Getir(int id) { ... }         // ← ACTION: bu metot çalışır

    [HttpPost]                                         // POST api/siparisler gelirse...
    public IActionResult Olustur(SiparisIstegi istek) { ... }   // ← ACTION
}
```

Plaza örneğiyle: Controller bir **departman**, action'lar o departmandaki **masalar.** Routing isteği doğru masaya yönlendiriyor; middleware'ler ve filter'lar yol boyunca, masaya varmadan önce çalışıyor.

- **Endpoint:** Genel isim: "bu adres + bu HTTP metodu → şu kod." Controller action'ı da, minimal API'deki `MapGet(...)` lambda'sı da birer endpoint'tir.
- **Action:** Endpoint'in controller'daki hali.
- **`IActionResult`:** Action'ın dönüş tipi, yani bir HTTP cevabı: `Ok(...)` → 200, `NotFound()` → 404, `BadRequest(...)` → 400.

## 6. parça: Model binding ve validation

### Adım 1: Model binding

Bir HTTP isteği aslında **düz metindir**. Action metodun ise tipli parametreler bekler: `int id`, `string kategori`, `SiparisIstegi istek`. Metni okuyup doğru parametreye koyan ve doğru tipe çeviren mekanizmaya **model binding** denir: `"42"` yazısını `int 42`'ye, JSON'u bir C# nesnesine çevirir.

#### Günlük hayattan: zarf

Birine mektup gönderiyorsun. Bilgi zarfın farklı yerlerinde duruyor:

- **Zarfın üstündeki adres:** "Atatürk Cad. No 42". Mektubun nereye gideceğini belirler.
- **Adresin altına eklenen notlar:** "Zil bozuk, kapıyı çalın." İsteğe bağlı ek bilgiler.
- **Zarfın üstündeki damga:** "ACİL". İçerikle değil, gönderimle ilgili bilgi.
- **Zarfın içindeki mektup:** Asıl içerik.

HTTP isteği de böyle:

```text
POST /api/siparisler/42/kalemler?indirimKodu=YAZ25      ← adres ve ek notlar
X-Kanal: mobil                                           ← damga (header)
{ "urunId": 7, "adet": 3 }                               ← zarfın içi (body)
```

| İsteğin neresi? | Örnek | Zarftaki karşılığı | Attribute | Tipik kullanım |
| --- | --- | --- | --- | --- |
| **Route** | `/siparisler/42` | Adres | `[FromRoute]` | Hangi kayıt? |
| **Query** | `?indirimKodu=YAZ25` | Ek not | `[FromQuery]` | Filtreleme, sayfalama, sıralama |
| **Header** | `X-Kanal: mobil` | Damga | `[FromHeader]` | Token, dil, idempotency key |
| **Body** | `{ "urunId": 7 }` | Mektup | `[FromBody]` | Oluşturulacak/güncellenecek veri |
| Form | dosya | | `[FromForm]` | Dosya yükleme (`IFormFile`) |
| DI | servis | | `[FromServices]` | Servisler |

```csharp
public record KalemEkleIstegi(int UrunId, int Adet);

[HttpPost("{siparisId:int}/kalemler")]
public IActionResult KalemEkle(
    [FromRoute] int siparisId,                       // 42
    [FromQuery] string? indirimKodu,                 // "YAZ25"
    [FromHeader(Name = "X-Kanal")] string kanal,     // "mobil"
    [FromBody] KalemEkleIstegi istek)                // { UrunId = 7, Adet = 3 }
{ ... }
```

#### Attribute'ları hep yazmak zorunda mısın?

Hayır. `[ApiController]` varsa çoğunu kendisi tahmin eder:

- Parametre bir **sınıf/record** ise → body
- Basit bir tip ve adı route şablonunda geçiyorsa → route
- Basit bir tip ve route'ta yoksa → query
- `IFormFile` → form; DI'a kayıtlı tip → servis (.NET 7+)

```csharp
[HttpPost("{siparisId:int}/kalemler")]
public IActionResult KalemEkle(int siparisId, string? indirimKodu, KalemEkleIstegi istek) { ... }
```

Header her zaman açıkça `[FromHeader]` ile yazılır.

Bir filtre sınıfını **query'den** okutmak istersen `[FromQuery]` yazmak şart, yoksa sınıf gördüğü için body'den okumaya çalışır:

```csharp
public record UrunFiltre(string? Kategori, int Sayfa = 1, int Boyut = 20);

[HttpGet]
public IActionResult Listele([FromQuery] UrunFiltre filtre) { ... }   // GET /api/urunler?kategori=kitap&sayfa=2
```

**GET isteklerinde body olmaz.** Veriler route'ta ve query'de durur; `[FromBody]` boş gövdeyi okumaya çalışır ve istek hata ile (genelde 400 ya da 415) reddedilir.

#### Arka planda

- Route, query ve header değerleri zaten metin. ASP.NET Core parametre adına göre değeri bulup tipe çevirir (`"42"` → `42`). Çeviri başarısız olursa (`"abc"` → `int`) hata `ModelState`'e yazılır.
- Body bir akış (stream) olarak gelir; `System.Text.Json` onu okuyup nesneye çevirir. Büyük/küçük harf duyarsızdır: JSON'daki `urunId`, C#'taki `UrunId` ile eşleşir.
- Body akışı **sadece bir kez okunabildiği için** bir action'da **en fazla bir tane** body parametresi olabilir.

### Ek: Header nedir, nerede kullanılır?

Header, isteğin **içeriği** değil, istek **hakkındaki** bilgidir. Zarf örneğinde mektup body'dir; "ACİL", "Kırılacak" gibi damgalar header'dır. Her header `Ad: Değer` şeklindedir.

```text
POST /api/siparisler HTTP/1.1
Host: api.kuryeapp.com
Authorization: Bearer eyJhbGciOiJIUzI1NiIs...      ← kimsin?
Content-Type: application/json                      ← body hangi formatta?
Accept-Language: tr-TR                              ← cevabı hangi dilde istiyorum?
Idempotency-Key: 7f3a9c1e-...                       ← bu isteğin benzersiz numarası

{ "restoranId": 5, "urunler": [ ... ] }             ← body
```

**İstek header'ları:**

| Header | Ne işe yarar? |
| --- | --- |
| `Authorization: Bearer <token>` | Giriş yapmış kullanıcının JWT token'ı. En önemlisi |
| `Content-Type: application/json` | Gönderilen body JSON formatında |
| `Accept: application/json` | Cevap JSON olarak isteniyor |
| `Accept-Language: tr-TR` | Hata mesajlarının dili |
| `Idempotency-Key` | Aynı ödeme isteği iki kez gelirse ikincisini tanımak için |
| `X-Correlation-Id` | Bir isteği bütün servislerin loglarında takip etmek için |

**Cevap header'ları:**

| Header | Ne işe yarar? |
| --- | --- |
| `Content-Type` | Cevabın formatı |
| `Location: /api/siparisler/42` | `201 Created`'da yeni kaydın adresi (`CreatedAtAction` ekler) |
| `Retry-After: 30` | `429`'da "30 saniye sonra tekrar dene" |
| `Cache-Control` | Cevabın ne kadar süre önbellekte tutulabileceği |

**Nerede görürsün?** Tarayıcıda F12 → Network → bir istek → Headers. Postman'de her isteğin altındaki Headers sekmesi; token için Authorization sekmesinde "Bearer Token".

**Kodda:**

1. **Çoğu zaman framework okur.** `Authorization` header'ını `UseAuthentication()` middleware'i okur, token'ı doğrular ve `context.User`'ı doldurur. Sen controller'da sadece `User` ile kullanıcıya ulaşırsın.
2. Kendi header'ını okumak:

```csharp
// Action'da
public IActionResult OdemeYap([FromHeader(Name = "Idempotency-Key")] string anahtar, OdemeIstegi istek) { ... }

// Middleware'de
var correlationId = context.Request.Headers["X-Correlation-Id"].ToString();

// Cevaba eklemek
context.Response.Headers["X-Correlation-Id"] = correlationId;
```

Kısacası: Body'de **iş verisi** taşınır, header'da **istekle ilgili ek bilgiler** (kim gönderiyor, hangi formatta, hangi dilde, kaçıncı deneme).

### Adım 2: Validation

Model binding veriyi nesneye çevirdi. Ama veri **doğru mu**? `adet = -5`, boş bir e-posta, 10.000 karakterlik bir isim... **İstemciden gelen veriye asla güvenilmez.** Frontend kontrol etse bile API'ye Postman'den doğrudan istek atılabilir.

Günlük hayattan: Bankada formu teslim ettin. Görevli önce formu kontrol ediyor: "TC kimlik numarası 11 hane değil", "tutar boş." Bu kontroller form işleme alınmadan **kapıda** yapılır.

#### Data annotations

```csharp
public record KalemEkleIstegi(
    [Range(1, int.MaxValue)] int UrunId,
    [Range(1, 50, ErrorMessage = "Adet 1 ile 50 arasında olmalı")] int Adet);

public record KayitIstegi(
    [Required, EmailAddress] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Sifre);
```

#### Arka planda

1. Model binding veriyi okur ve çevirir; çeviri hatalarını **`ModelState`**'e yazar.
2. Attribute'lardaki kuralları kontrol eder; uymayanları da `ModelState`'e yazar.
3. **`[ApiController]` varsa** `ModelState` geçersizse action **hiç çalışmaz** ve otomatik `400` döner. Bunu yapan bir **action filter**. Cevap standart formatta gelir:

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Adet": [ "Adet 1 ile 50 arasında olmalı" ] }
}
```

`[ApiController]` yoksa kontrolü kendin yaparsın: `if (!ModelState.IsValid) return BadRequest(ModelState);`

Minimal API'de bu filter yok; .NET 10 ile minimal API'ye de dahili validation geldi: `builder.Services.AddValidation();`.

#### FluentValidation

Kurallar karmaşıklaşınca ayrı bir sınıfa taşınır:

```csharp
public class KayitIstegiValidator : AbstractValidator<KayitIstegi>
{
    public KayitIstegiValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Sifre).NotEmpty().MinimumLength(8)
            .Matches("[A-Z]").WithMessage("En az bir büyük harf olmalı");
    }
}
```

Model sade kalır, kurallar tek yerde durur (SRP) ve test edilebilir. Gerçek projelerde genelde MediatR pipeline behavior'ı ya da endpoint filter ile otomatik çalıştırılır (10. konu).

#### Input validation ve iş kuralı

- **Input validation:** Verinin **şekli** doğru mu? Sadece gelen veriye bakarak karar verilir (boş mu, format, sınır). → Data annotations / FluentValidation, kapıda, `400`.
- **İş kuralı:** Veri sistemin **durumuna** göre geçerli mi? Veritabanına bakmak gerekir (stok yeterli mi, kupon kullanılmış mı). → Servis ya da domain, genelde `409 Conflict` ya da `422`.

Ayırt etmenin sorusu: **"Karar vermek için veritabanına bakmam gerekiyor mu?"**

Eşzamanlılık tuzağı: "Bu kullanıcı kuponu kullanmış mı?" kontrolünden sonra kaydetmek, aynı anda gelen iki istekte ikisinin de kontrolü geçmesine yol açabilir (check-then-act). Kesin çözüm veritabanında `(KullaniciId, KuponId)` üzerinde bir **unique constraint**.

### 🧪 Alıştırma

```text
GET /api/urunler?kategori=kitap&sayfa=2
```

1. `kategori` ve `sayfa` isteğin neresinde duruyor, action'da nasıl alırsın?
2. `[FromBody] UrunFiltre filtre` neden olmaz?
3. Şunlar input validation mı, iş kuralı mı? (a) Adet 1–50 arası (b) E-posta formatı (c) Ürün stokta olmalı (d) Aynı kullanıcı aynı kuponu iki kez kullanamaz

<details>
<summary>Cevap</summary>

1. Query'de. `Listele(string? kategori, int sayfa = 1)` ya da `Listele([FromQuery] UrunFiltre filtre)`.
2. GET'te body olmaz; `[FromBody]` boş gövdeyi okumaya çalışır ve istek reddedilir.
3. (a) ve (b) input validation; (c) ve (d) iş kuralı. (d) ayrıca unique constraint ile korunmalı.

</details>

### 💡 Mülakat notu: Model binding ve validation

Model binding, istekteki metin verilerini action parametrelerine koyar ve tipe çevirir: route (hangi kayıt), query (filtre/sayfalama), body (JSON, en fazla bir tane), header (istek hakkında bilgi). `[ApiController]` çoğunu tahmin eder. GET'te body olmaz. Validation için data annotations ya da FluentValidation kullanılır; hatalar `ModelState`'e düşer, `[ApiController]` otomatik `400` (ValidationProblemDetails) döner. Input validation verinin şeklini (`400`), iş kuralı sistemin durumunu (`409`/`422`) kontrol eder.

## 7. parça: Configuration ve Options pattern

### Adım 1: Configuration

Bağlantı cümlesi, JWT anahtarı, dış API adresi gibi değerler **ortama göre değişir** ve koda gömülmez, dışarıdan okunur.

Günlük hayattan: Telefon fabrika ayarlarıyla gelir, sen bazılarını değiştirirsin, şirket telefonuysa şirketin zorunlu ayarları seninkinin de üstündedir. ASP.NET Core'da ayarlar katmanlar halinde okunur ve **sonra gelen, öncekini ezer:**

```text
1. appsettings.json                  ← fabrika ayarları
2. appsettings.{Ortam}.json          ← ortama özel (Development, Production)
3. User secrets                      ← sadece Development'ta, senin bilgisayarında
4. Environment variables             ← sunucuda / Docker'da
5. Komut satırı argümanları          ← en son ve en güçlü
```

```json
{
  "ConnectionStrings": { "Default": "Host=localhost;Database=kurye;Username=postgres;Password=postgres" },
  "Odeme": { "ApiAdresi": "https://sandbox.odeme.com", "TimeoutSaniye": 10 }
}
```

```csharp
var adres = builder.Configuration["Odeme:ApiAdresi"];                  // iç içe alanlar ":" ile
var timeout = builder.Configuration.GetValue<int>("Odeme:TimeoutSaniye");
var baglanti = builder.Configuration.GetConnectionString("Default");
```

**Ortamlar:** Uygulama ortamını `ASPNETCORE_ENVIRONMENT`'tan öğrenir (`Development`, `Staging`, `Production`). `dotnet run`'da `launchSettings.json` bunu `Development` yapar; hiç verilmezse varsayılan **`Production`**'dır.

```csharp
if (app.Environment.IsDevelopment())
    app.MapOpenApi();
```

**Docker'da environment variable:** İç içe alanlarda `:` yerine `__` kullanılır:

```yaml
environment:
  - ConnectionStrings__Default=Host=postgres;Database=kurye;Username=app;Password=gizli
  - Odeme__TimeoutSaniye=30
```

Aynı Docker image'ı her ortamda kullanılır; farklılıklar environment variable'larla verilir.

**Secret'lar:** Şifre ve anahtarlar `appsettings.json`'a yazılmaz; o dosya Git'e gider. Geliştirmede `dotnet user-secrets set "Jwt:Key" "..."` (projenin dışında saklanır), canlıda environment variable ya da Azure Key Vault.

### Adım 2: Options pattern

`Configuration["Odeme:TimeoutSaniye"]` ile okumanın sorunları: sihirli metinler (yanlış yazarsan sessizce `null`/`0`), tip yok, test zor. Options pattern'de bir bölümü **tipli bir sınıfa bağlarsın:**

```csharp
public class OdemeAyarlari
{
    public const string Bolum = "Odeme";
    [Required, Url] public string ApiAdresi { get; set; } = "";
    [Range(1, 120)] public int TimeoutSaniye { get; set; }
}

builder.Services.AddOptions<OdemeAyarlari>()
    .Bind(builder.Configuration.GetSection(OdemeAyarlari.Bolum))
    .ValidateDataAnnotations()
    .ValidateOnStart();            // hatalı ayar uygulama AÇILIRKEN yakalanır (fail fast)

public class OdemeServisi(IOptions<OdemeAyarlari> secenekler)
{
    private readonly OdemeAyarlari _ayarlar = secenekler.Value;
}
```

Testte: `Options.Create(new OdemeAyarlari { ... })`.

#### IOptions, IOptionsSnapshot, IOptionsMonitor

| Interface | Yaşam süresi | Değer ne zaman okunur? | Nerede? |
| --- | --- | --- | --- |
| `IOptions<T>` | Singleton | **Bir kez**, ilk kullanımda (lazy). Değişiklikleri görmez | Değişmeyen ayarlar, çoğu durum |
| `IOptionsSnapshot<T>` | **Scoped** | **Her istekte** yeniden; istek boyunca sabit | Değişebilen ayarlar, Scoped/Transient servislerde |
| `IOptionsMonitor<T>` | Singleton | **Her zaman güncel** (`CurrentValue`), değişince haber verir (`OnChange`) | Singleton servisler ve `BackgroundService` |

Fotoğraf benzetmesi: `IOptions` açılışta çekilmiş tek fotoğraf, `IOptionsSnapshot` her müşteri gelince çekilen yeni fotoğraf, `IOptionsMonitor` canlı kamera.

```csharp
public class Temizleyici(IOptionsMonitor<TemizlikAyarlari> ayarlar) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            // ... iş ...
            await Task.Delay(ayarlar.CurrentValue.BeklemeSuresi, ct);   // her turda güncel değer
        }
    }
}
```

Tuzak: `CurrentValue`'yu constructor'da bir alana kopyalarsan elinde yine o anki fotoğraf kalır.

`IOptionsSnapshot` bir `BackgroundService`'e (Singleton) alınamaz: **captive dependency**.

### Ek: Eager ve lazy

İkisi de "bir şey **ne zaman** oluşturulur/yüklenir?" sorusunun cevabı.

- **Eager:** Hemen, en başta; kullanılsa da kullanılmasa da. (Restoran sabah bütün yemekleri hazırlıyor.)
- **Lazy:** İlk ihtiyaç anında; kullanılmazsa hiç. (Yemek sipariş gelince pişiriliyor.)

```csharp
public static readonly AyarlarEager Ornek = new AyarlarEager();                // eager
private static readonly Lazy<AyarlarLazy> _ornek = new(() => new AyarlarLazy()); // lazy, .Value'da oluşur
```

| | Eager | Lazy |
| --- | --- | --- |
| Artısı | İlk kullanımda bekleme yok | Kullanılmazsa maliyet yok |
| Eksisi | Kullanılmayacak şey için de maliyet | İlk kullanımda bekleme |
| Ne zaman? | Ucuz ya da kesin kullanılacak | Pahalı ve belki kullanılmayacak |

Başka yerlerde: `IOptions<T>` (lazy), LINQ deferred execution (tembel), EF Core eager loading (`Include`, tek sorgu) ve lazy loading (ilk erişimde ayrı sorgu → **N+1 problemi**).

### 💡 Mülakat notu: Configuration ve Options

Configuration katmanlı okunur, sonra gelen öncekini ezer: `appsettings.json` → `appsettings.{Ortam}.json` → user secrets → environment variables → komut satırı. Ortamı `ASPNETCORE_ENVIRONMENT` belirler (varsayılan Production); Docker'da iç içe ayarlar `__` ile verilir. Secret'lar repoya girmez. Options pattern bir bölümü tipli sınıfa bağlar; `ValidateOnStart` ile fail fast. `IOptions` bir kez okur (Singleton), `IOptionsSnapshot` her istekte (Scoped, Singleton'a alınamaz), `IOptionsMonitor` her zaman günceldir (Singleton ve `BackgroundService` için).

## 8. parça: Logging

Canlıda debugger açamazsın; uygulamanın ne yaptığını gösteren tek şey loglar. Uçaktaki kara kutu gibi: Ancak düzgün kaydedilmişse işe yarar.

```csharp
public class SiparisServisi(ILogger<SiparisServisi> logger)    // <T> = logun kategorisi
{
    public async Task OlusturAsync(SiparisIstegi istek)
    {
        logger.LogInformation("Sipariş oluşturuluyor. Kullanıcı: {KullaniciId}, Restoran: {RestoranId}",
            istek.KullaniciId, istek.RestoranId);
    }
}
```

### Seviyeler

| Seviye | Ne zaman? | Örnek |
| --- | --- | --- |
| `Trace` / `Debug` | Geliştirirken ayrıntılı iz | "Cache anahtarı: urun:42" |
| `Information` | Normal akıştaki önemli olaylar | "Sipariş 1532 oluşturuldu" |
| `Warning` | Beklenmedik ama sistem devam ediyor | "Ödeme API'si 2. denemede başarılı" |
| `Error` | Bir işlem başarısız oldu | "Sipariş 1532 kaydedilemedi" + exception |
| `Critical` | Uygulama çalışamaz durumda | "Veritabanına bağlanılamıyor" |

```json
"Logging": {
  "LogLevel": {
    "Default": "Information",
    "Microsoft.AspNetCore": "Warning"
  }
}
```

### Structured logging

```csharp
logger.LogInformation($"Sipariş {siparisId} oluşturuldu");          // ❌ string interpolation → düz metin
logger.LogInformation("Sipariş {SiparisId} oluşturuldu", siparisId);  // ✅ message template
```

Ekranda ikisi aynı görünür. Ama ikincisi metnin yanında `SiparisId = 1532`'yi **ayrı bir alan** olarak gönderir; Seq, Elasticsearch, Loki gibi sistemlerde `SiparisId = 1532` diye **sorgulanabilir.** Ayrıca seviye kapalıysa metni hiç oluşturmadığı için daha performanslıdır. (Arşivde dosyayı tek bir etiketle değil, "Kişi / Ay / Tür" alanlarıyla saklamak gibi.)

### Exception loglamak ve stack trace

**Stack trace**, hatanın oluştuğu noktaya hangi metot çağrılarıyla gelindiğinin listesidir (dosya ve satır numaralarıyla). En üstte hatanın gerçek yeri, aşağı doğru onu çağıranlar:

```text
System.NullReferenceException: Object reference not set to an instance of an object.
   at FiyatHesaplayici.Hesapla(Sepet sepet) in FiyatHesaplayici.cs:line 30     ← gerçek yer
   at SiparisServisi.Kaydet() in SiparisServisi.cs:line 20
   at SiparisController.Olustur() in SiparisController.cs:line 10
```

```csharp
catch (Exception ex)
{
    logger.LogError("Hata: " + ex.Message);          // ❌ sadece bir cümle, nerede olduğu yok
    logger.LogError(ex, "Sipariş kaydedilemedi");    // ✅ tip, mesaj, stack trace, inner exception'lar
}
```

**`throw ex;` ve `throw;`:**

```csharp
catch (Exception ex)
{
    logger.LogError(ex, "Kaydetme hatası");
    throw ex;      // ❌ stack trace BU satırdan yeniden başlar, gerçek yer (FiyatHesaplayici) kaybolur
    // throw;      // ✅ yakalanan hata olduğu gibi fırlatılır, orijinal stack trace korunur
}
```

`throw ex;` "bu nesneyi yeni bir hata olarak fırlat" demektir; .NET izi fırlatıldığı yerden yeniden doldurur. `throw;` "yakaladığım hatayı olduğu gibi fırlatmaya devam et" demektir. (Kaza tutanağını olduğu gibi iletmek ile yırtıp "kaza benim masamda oldu" diye yenisini yazmak.)

Sarmalamak istersen orijinali iç exception olarak ver: `throw new SiparisKaydedilemediException("...", ex);`

Kural: **Tekrar fırlatacaksan `throw;`, sarmalayacaksan `new ...Exception("...", ex)`, `throw ex;` asla.**

### Serilog ve neyi loglamamalı?

Gerçek projelerde genelde **Serilog**: Aynı `ILogger` arayüzü kullanılır, loglar sink'lere yazılır (konsol, dosya, Seq, Elasticsearch). `UseSerilogRequestLogging()` her istek için tek satırlık özet verir.

**Şifre, token, kart numarası ve gereksiz kişisel veri asla loglanmaz.** Mümkünse e-posta yerine kullanıcı Id'si loglanır.

### 🧪 Alıştırma

```csharp
logger.LogInformation($"Kullanıcı giriş yaptı: {email}, şifre: {sifre}");
```

Bu satırda iki sorun var. Nedir?

<details>
<summary>Cevap</summary>

1. String interpolation: düz metin olur, değerler ayrı alan olarak gitmez ve sorgulanamaz. Message template kullanılmalı.
2. Şifre asla loglanmaz. E-posta da kişisel veri; mümkünse kullanıcı Id'si loglanmalı:

```csharp
logger.LogInformation("Kullanıcı giriş yaptı. KullaniciId: {KullaniciId}", kullanici.Id);
```

</details>

### 💡 Mülakat notu: Logging

`ILogger<T>` DI'dan gelir, `T` kategoridir. Seviyeler Trace → Critical; minimum seviye `Logging:LogLevel` ile ayarlanır. Structured logging için `$"..."` değil message template kullanılır. Exception `LogError(ex, "...")` ile verilir ki stack trace kaydedilsin; tekrar fırlatırken `throw;` kullanılır. Gerçek projelerde Serilog + Seq/Elasticsearch. Şifre, token ve hassas veri loglanmaz.

## 9. parça: Global exception handling ve ProblemDetails

### Sorun

Her action'a try/catch yazmak: tekrar, her endpoint'te farklı hata formatı, unutulan yerlerde iç detayların sızması. Çözüm: **Hataları tek bir yerde, pipeline'ın en dışında yakalamak.**

### ProblemDetails: standart hata formatı

RFC 9457 (eski adıyla RFC 7807):

```json
{
  "type": "https://httpstatuses.io/404",
  "title": "Sipariş bulunamadı",
  "status": 404,
  "detail": "1532 numaralı sipariş bulunamadı.",
  "instance": "/api/siparisler/1532",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-..."
}
```

Validation hatasındaki `ValidationProblemDetails` da bunun bir türü. İstemci her hatayı tek bir şekilde okur.

### IExceptionHandler (.NET 8+)

```csharp
public class BulunamadiException(string mesaj) : Exception(mesaj);
public class IsKuraliException(string mesaj) : Exception(mesaj);

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, baslik) = exception switch
        {
            BulunamadiException => (StatusCodes.Status404NotFound, "Kayıt bulunamadı"),
            IsKuraliException   => (StatusCodes.Status409Conflict, "İşlem yapılamadı"),
            _                   => (StatusCodes.Status500InternalServerError, "Beklenmeyen bir hata oluştu")
        };

        if (status == 500)
            logger.LogError(exception, "Beklenmeyen hata");

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = baslik,
                Detail = status == 500 ? null : exception.Message   // 500'de iç detay sızdırma
            }
        });
    }
}

// Program.cs
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
app.UseExceptionHandler();             // pipeline'ın EN BAŞINA
```

Action'lar temiz kalır: `public async Task<IActionResult> Getir(int id) => Ok(await servis.GetirAsync(id));`

**Arka planda:** `UseExceptionHandler()` bir middleware; `next`'i try/catch ile sarar ve hata olursa kayıtlı `IExceptionHandler`'ları sırayla çağırır (biri `true` dönerse durur). **Sadece kendisinden sonra gelenleri** sarabildiği için en başta olmalı; içeride bir yerdeyse ondan önceki middleware'lerin (authentication, kendi middleware'lerin) hataları yakalanmaz ve istemciye çıplak 500 gider.

**Altın kural:** 500'de istemciye exception mesajı ve stack trace **gönderilmez** (saldırgana sistemin içini anlatır). İstemciye genel mesaj ve `traceId` gider; ayrıntılar loglanır ve `traceId` ile bulunur.

### Exception mı, Result mı?

- **Beklenmeyen durumlar** (veritabanı çöktü, null geldi) → exception, global handler 500'e çevirir.
- **Beklenen iş sonuçları** (stok yok, kupon kullanılmış) → birçok ekip Result pattern ile döner ve ProblemDetails'e çevirir; exception fırlatmak görece pahalıdır ve akışı gizler. Özel exception + handler yaklaşımı da yaygın ve kabul edilir.

### 💡 Mülakat notu: Global exception handling

Hatalar tek bir yerde yakalanır: `IExceptionHandler` + `AddProblemDetails()` + `app.UseExceptionHandler()` (pipeline'ın en başında). Exception tipine göre durum kodu belirlenir (404, 409, 500) ve cevap ProblemDetails formatında yazılır. 500'de iç detay istemciye gitmez; loglanır ve `traceId` ile bulunur. Beklenmeyen hatalar için exception, beklenen iş hataları için Result ya da özel exception.

## 10. parça: Rate limiting

Bir istemcinin belirli sürede yapabileceği istek sayısını sınırlamak. Neden: brute force (login'e saniyede yüzlerce şifre), kaynakları korumak, ücretli dış API maliyeti. Limit aşılınca **`429 Too Many Requests`** + `Retry-After` döner (short-circuit).

### Dört algoritma

**1. Fixed window:** Zaman sabit dilimlere bölünür, her dilimde en fazla N istek; dilim bitince sayaç sıfırlanır. (Müze: her saat başı 100 ziyaretçi.) Sorunu: **sınır anında patlama.** Dakikada 100 limitinde 12:00:59'da 100 + 12:01:00'da 100 = 2 saniyede 200 istek.

**2. Sliding window:** "**Son** 1 dakikada kaç istek?" Pencere küçük parçalara bölünür; sınır patlamasını büyük ölçüde engeller.

**3. Token bucket:** Kovada en fazla N jeton, kova sabit hızla dolar, her istek bir jeton harcar. (Otomatik dolan ulaşım kartı: biriken hakları arka arkaya kullanabilirsin ama ortalama sınırlı.) Kısa patlamalara izin verir; API'lerde yaygın.

**4. Concurrency:** Zamana değil, **aynı anda** işlenen istek sayısına bakar. (20 masalı restoran.) `SemaphoreSlim(20, 20)`'nin aynısı; ağır işler için.

### Kodda (.NET 7+)

```csharp
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    o.AddPolicy("girisLimiti", context =>                       // IP başına ayrı sayaç
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
            factory: _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));

    o.AddTokenBucketLimiter("genel", x =>
    {
        x.TokenLimit = 20;
        x.TokensPerPeriod = 5;
        x.ReplenishmentPeriod = TimeSpan.FromSeconds(1);
    });

    o.AddConcurrencyLimiter("rapor", x => x.PermitLimit = 3);
});

app.UseRateLimiter();

[EnableRateLimiting("girisLimiti")]
[HttpPost("giris")]
public IActionResult Giris(GirisIstegi istek) { ... }
// Minimal API: .RequireRateLimiting("girisLimiti")
```

### İki tuzak

1. **Partition yoksa limit herkes için ortak.** Doğrudan `AddFixedWindowLimiter("giris", ...)` ile tanımlanan limit **bütün kullanıcılar** için tek bir sayaçtır. "Dakikada 5" toplam 5 demektir: Yoğun saatte 6. kişi 429 alır, bir saldırgan da dakikada 5 istekle herkesin girişini engelleyebilir. Kullanıcı ya da IP başına limit için `RateLimitPartition` ile anahtar verilir.
2. **Sayaçlar her kopyanın kendi belleğinde.** 3 kopya varsa "dakikada 100" fiilen 300 olur. Dağıtık limit için Redis tabanlı sayaç ya da gateway (YARP, Nginx, Azure API Management) seviyesinde limit.

### 🧪 Alıştırma

1. Login'i brute force'a karşı korumak için hangi algoritma ve hangi partition anahtarı?
2. Login'e partition'sız `AddFixedWindowLimiter("giris", x => { x.PermitLimit = 5; x.Window = TimeSpan.FromMinutes(1); })` uygulandı. Yoğun saatte ne olur?

<details>
<summary>Cevap</summary>

1. Düşük ve katı bir limit: fixed ya da sliding window daha uygun (token bucket biriken jetonlarla bir anda çok deneme hakkı verir). Login sırasında kullanıcı henüz giriş yapmadığı için Id'si yok; anahtar **IP**, daha iyisi **IP + denenen kullanıcı adı**. Ek olarak hesap kilitleme (Identity lockout) ve CAPTCHA.
2. Limit herkes için ortak: dakikada toplam 5 giriş. Normal kullanıcılar 429 alır; bir saldırgan dakikada 5 istekle herkesin girişini engelleyebilir.

</details>

### 💡 Mülakat notu: Rate limiting

Rate limiting, belirli sürede yapılabilecek istek sayısını sınırlar; aşılınca 429 + Retry-After. .NET 7+'da `AddRateLimiter` + `UseRateLimiter` + `[EnableRateLimiting]`. Fixed window (sınır patlaması riski), sliding window (daha düzgün), token bucket (patlamaya izin, ortalamayı sınırlar), concurrency (aynı anda N). Partition yoksa limit herkes için ortaktır. Sayaçlar kopya başınadır; dağıtık sistemde Redis ya da gateway gerekir.

---

## Tekrar için tek sayfalık özet

| Konu | Tek cümlede | Akılda kalsın diye |
| --- | --- | --- |
| Singleton | Uygulama boyunca tek nesne; thread-safe olmalı | Restoranın tek mutfağı |
| Scoped | İstek başına tek nesne; aynı istekte herkes aynısını alır | Masanın adisyonu |
| Transient | Her enjekte edildiği yerde yeni nesne | Peçete |
| "İstemek" | Constructor parametresi, metot çağrısı değil | |
| Captive dependency | Singleton'ın içine Scoped/Transient koymak; onu da Singleton'a çevirir | Adisyonu duvara çivilemek |
| Çözüm | Servisi Scoped yap ya da `IServiceScopeFactory` ile ihtiyaç anında scope aç | Her siparişe yeni adisyon |
| SemaphoreSlim | `(başlangıç, maksimum)` boş yer; `WaitAsync` / `Release`; içinde `await` olabilir | Kapı görevlisi |
| Pipeline | İsteğin sırayla geçtiği middleware zinciri; dönüşte ters sırayla | Plaza görevlileri |
| `next` | Sıradaki halkayı tutan `RequestDelegate` (delegate tipi) | Rehberdeki sıradaki kişi |
| Short-circuit | `next` çağrılmaz, cevabı middleware verir; kararı bir `if` verir | Kimliksizi geri çeviren güvenlik |
| Use / Run / Map | Use sıradakini çağırabilir, Run bitirir, Map dallandırır | |
| Sıra | Exception handler en dışta; authentication, authorization'dan önce | |
| Middleware sınıfı | Bir kez oluşturulur; Scoped servisler `InvokeAsync` parametresinden | |
| Middleware vs filter | Middleware: ham istek, her istek. Filter: action ve parametreler belli, seçili controller'lar | Depo girişindeki tarayıcı / paketi açan görevli |
| Routing | Adres + HTTP metodu → endpoint; birebir parça, parametreden önceliklidir | Kat tabelası |
| Controller / Minimal API | Sınıf + attribute'lar / lambda + `MapGroup` | |
| Model binding | Route (hangi kayıt), query (filtre), body (veri, tek), header (istek hakkında) | Zarf |
| Validation | Data annotations / FluentValidation → ModelState → otomatik 400 | Bankada formu kapıda kontrol |
| Input vs iş kuralı | Şekil (400) / sistemin durumu, veritabanına bakılır (409/422) | |
| Configuration | Katmanlı; sonra gelen ezer; ortam `ASPNETCORE_ENVIRONMENT`; Docker'da `__` | Fabrika ayarları |
| Options | Tipli sınıf + `ValidateOnStart`. IOptions bir kez, Snapshot her istek, Monitor canlı | Fotoğraf / canlı kamera |
| Logging | `ILogger<T>`, message template, `LogError(ex, ...)`, `throw;` | Kara kutu |
| Exception handling | `IExceptionHandler` + ProblemDetails, en başta; 500'de detay yok, `traceId` | |
| Rate limiting | 429; fixed / sliding / token bucket / concurrency; partition; kopya başına sayaç | Müze, ulaşım kartı, restoran masaları |
