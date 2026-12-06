# 2. SOLID ve Design Pattern'ler: Mülakat Soruları

Önce sesli cevapla (mülakattaymış gibi, 30-60 saniye), sonra cevabı aç. ⭐ işaretliler en sık sorulanlar.

---

## A. OOP temelleri

### 1. ⭐ OOP'nin dört prensibi nedir? Her birini bir cümleyle anlat.

<details>
<summary>Cevap</summary>

- **Encapsulation (kapsülleme):** Veriyi dışarıya kapatıp değişikliği sadece kuralı koruyan metotlar üzerinden yaptırmak. Örnek: `Bakiye { get; private set; }` ve içinde "yetersiz bakiye" kontrolü olan `ParaCek()`.
- **Inheritance (kalıtım):** Bir sınıfın başka bir sınıftan türeyip onun üyelerini devralması; "bir türüdür" ilişkisi.
- **Polymorphism (çok biçimlilik):** Aynı çağrının, nesnenin gerçek tipine göre farklı davranması. `odeme.OdemeAl()` kredi kartında başka, havalede başka çalışır.
- **Abstraction (soyutlama):** Ne yapıldığını gösterip nasıl yapıldığını gizlemek. Arabayı kullanmak için motorun nasıl çalıştığını bilmen gerekmez; direksiyon ve pedallar yeter. Kodda interface ve abstract class.

</details>

### 2. Encapsulation ile abstraction arasındaki fark nedir?

<details>
<summary>Cevap</summary>

Encapsulation **veriyi korumakla** ilgilidir: iç durumu gizler, değişikliği kontrollü metotlara bırakır (nasıl değiştirilir?). Abstraction **karmaşıklığı gizlemekle** ilgilidir: kullanana sadece gereken arayüzü gösterir (ne yapılır?). Encapsulation sınıfın içini korur, abstraction dışarıya sade bir yüz sunar.

</details>

### 3. ⭐ Overloading ile overriding arasındaki fark nedir?

<details>
<summary>Cevap</summary>

- **Overloading:** Aynı sınıfta aynı isimde, parametreleri farklı birden fazla metot. Hangisinin çağrılacağına **derleme zamanında**, değişkenin tanımlı tipine bakılarak karar verilir (compile-time polymorphism).
- **Overriding:** Alt sınıfın, üst sınıfın `virtual`/`abstract` metodunu `override` ile yeniden yazması. Hangisinin çalışacağına **çalışma zamanında**, nesnenin gerçek tipine bakılarak karar verilir (runtime polymorphism).

Sadece dönüş tipi farklı olan iki metot overload sayılmaz, derlenmez.

</details>

### 4. abstract metot ile virtual metot arasındaki fark nedir?

<details>
<summary>Cevap</summary>

- **abstract:** Gövdesi yoktur; alt sınıf **override etmek zorundadır**. Sadece abstract class içinde olabilir.
- **virtual:** Gövdesi vardır (varsayılan davranış); alt sınıf **isterse** override eder.

</details>

### 5. Alt sınıfta `override` yerine `new` yazarsan ne olur?

<details>
<summary>Cevap</summary>

Metot override edilmez, **gizlenir** (method hiding). Hangi metodun çalışacağına değişkenin **tanımlı tipine** göre karar verilir. `Gonderi g = new Koli(); g.Hesapla();` üst sınıfın metodunu çağırır; polymorphism çalışmaz. Genelde bir tasarım hatasının işaretidir.

</details>

### 6. Zengin (rich) ve anemik (anemic) domain modeli nedir?

<details>
<summary>Cevap</summary>

- **Zengin model:** Nesne hem veriyi hem de kurallarını taşır. Setter'lar kapalıdır, değişiklik `TeslimEt()` gibi metotlarla ve kural kontrolüyle yapılır. Encapsulation'ın domain'e uygulanmasıdır ve DDD'nin temelidir.
- **Anemik model:** Nesne sadece `get; set;` alanlarından oluşur; kurallar dışarıdaki servislerdedir. Herhangi bir kod kuralı atlayıp veriyi değiştirebilir. DDD'de anti-pattern sayılır.

</details>

### 7. ⭐ Dependency injection arka planda nasıl çalışır? `AddScoped<IMailService, SmtpMailService>()` dediğinde ne olur?

<details>
<summary>Cevap</summary>

1. **Kayıt:** Container bir eşleştirme tablosuna "`IMailService` istenirse `SmtpMailService` oluştur, ömrü Scoped" diye not alır.
2. **Çözümleme:** Bir controller'ın constructor'ı `KargoServisi` istediğinde container, `KargoServisi`'nin constructor parametrelerine bakar. `IMailService` görünce tablodan `SmtpMailService`'i bulur, onun da bağımlılıklarını aynı şekilde çözer, nesneleri oluşturup constructor'a verir.
3. **Çalışma:** `KargoServisi` sadece interface'i bilir; `_mail.Gonder()` çağrısında nesnenin gerçek tipi olan `SmtpMailService`'in metodu çalışır (runtime polymorphism).

Faydası: Uygulamayı değiştirmek için sadece kayıt satırı değişir; testte sahte bir uygulama verilebilir.

</details>

### 8. ⭐ "Composition over inheritance" ne demek? Ne zaman kalıtım doğru?

<details>
<summary>Cevap</summary>

Davranış paylaşmak için önce kalıtımı değil, bir nesnenin içinde başka bir nesne tutmayı (birleştirmeyi) düşün demek. Kalıtım "**bir türüdür**" (Koli bir Gönderidir), composition "**sahiptir**" (Arabanın motoru vardır) ilişkisidir.

Kalıtımın sorunları: C#'ta tek kalıtım hakkı var, alt sınıf üst sınıfa sıkı bağlanır, özellik kombinasyonları sınıf patlamasına yol açar (`LoglayanCacheliServis`...). Composition ile parça çalışma zamanında değiştirilebilir (interface üzerinden) ve test edilebilir.

Kalıtım, gerçekten bir "türüdür" ilişkisi varsa ve alt sınıf üst sınıfın sözünü tam tutuyorsa (Liskov) doğrudur.

</details>

### 9. Bir arkadaşın loglama için `LoglayanServis` adında bir üst sınıf yazmış, bütün servisler bundan türüyor. Ne dersin?

<details>
<summary>Cevap</summary>

Loglamak servisin **ne olduğu** değil, **kullandığı** bir şey; "KargoServisi bir LoglayanServis'tir" anlamlı değil. Tek kalıtım hakkını harcar, logger değiştirilemez ve test edilemez. Doğrusu composition: constructor'dan `ILogger<KargoServisi>` alıp onu kullanmak. ASP.NET Core zaten böyle çalışıyor.

</details>

---

## B. SOLID

### 10. ⭐ SOLID'in harfleri neyi ifade eder?

<details>
<summary>Cevap</summary>

- **S**ingle Responsibility: Bir sınıfın değişmek için tek bir nedeni olmalı.
- **O**pen/Closed: Genişlemeye açık, değişikliğe kapalı; yeni özellik yeni sınıfla eklenir.
- **L**iskov Substitution: Alt sınıf, üst sınıfın yerine programı bozmadan kullanılabilmeli.
- **I**nterface Segregation: Kimse kullanmadığı metotlara bağımlı olmaya zorlanmamalı; küçük interface'ler.
- **D**ependency Inversion: Üst seviye kod alt seviye koda değil, soyutlamaya bağlı olmalı.

</details>

### 11. ⭐ SRP "bir sınıf tek bir iş yapmalı" demek mi?

<details>
<summary>Cevap</summary>

Tam olarak değil. Doğru tanım: **"Bir sınıfın değişmek için tek bir nedeni olmalı."** Yani tek bir paydaşa/sorumluluk alanına hizmet etmeli. Bir `Kullanici` sınıfında doğrulama, veritabanına kaydetme ve rapor üretme varsa üç farklı değişim nedeni (iş kuralı, veritabanı, rapor formatı) var demektir. Kayıt repository'ye, rapor ayrı bir sınıfa taşınır. Abartıp her metodu ayrı sınıfa bölmek de yanlıştır; birlikte değişen şeyler birlikte durur.

</details>

### 12. ⭐ OCP'yi bir örnekle anlat. Her `if` OCP ihlali midir?

<details>
<summary>Cevap</summary>

Ödeme yöntemleri `if (tur == "Kart") ... else if (tur == "Havale")` şeklinde yazılmışsa, her yeni yöntemde çalışan kodu açmak gerekir. OCP'ye uygun hali: `IOdemeYontemi` interface'i, her yöntem için ayrı bir sınıf. Yeni yöntem = yeni sınıf + DI kaydı; `OdemeServisi` değişmez. Bu, polymorphism sayesinde çalışır.

Her `if` ihlal değildir. OCP, **sık değişmesi/genişlemesi beklenen** noktalarda uygulanır. Hiç değişmeyecek iki durumlu bir `if` için interface yazmak gereksiz karmaşıklıktır.

</details>

### 13. ⭐ Liskov Substitution Principle nedir? Klasik bir ihlal örneği ver.

<details>
<summary>Cevap</summary>

Bir alt sınıf, üst sınıfın kullanıldığı her yerde programı bozmadan onun yerine geçebilmelidir; üst sınıfın verdiği sözü bozmamalıdır.

Örnekler:
- `Kus.Uc()` metodu var, `Penguen : Kus` uçamadığı için exception fırlatıyor. Çözüm: uçma yeteneğini `IUcabilen` gibi ayrı bir interface'e almak.
- `Kare : Dikdortgen`: Genişliği değiştirince yükseklik de değişiyor, dikdörtgen bekleyen kod yanlış alan hesaplıyor.
- .NET'ten: `ReadOnlyCollection<T>`'nin `IList<T>.Add`'de `NotSupportedException` fırlatması.

İşaretleri: override'da `NotSupportedException`/`NotImplementedException` fırlatmak, `if (x is AltTip)` kontrolleri, boş override'lar.

</details>

### 14. Bu kodda sorun var mı?

```csharp
public class Hesap { public virtual void ParaCek(decimal t) { /* ... */ } }
public class VadeliHesap : Hesap
{
    public override void ParaCek(decimal t) => throw new InvalidOperationException("Vade dolmadı");
}
```

<details>
<summary>Cevap</summary>

Liskov ihlali. `Hesap` "benden para çekilebilir" diye söz veriyor, `VadeliHesap` bu sözü bozuyor. Hesaplar üzerinde döngüyle para çeken bir kod vadeli hesapta patlar. Çözüm: `IParaCekilebilir` interface'i; `VadesizHesap` bunu uygular, `VadeliHesap` uygulamaz. Hata çalışma zamanında değil, derleme zamanında yakalanır.

</details>

### 15. ISP nedir? Backend'de nerede karşına çıkar?

<details>
<summary>Cevap</summary>

Bir sınıf kullanmadığı metotlara bağımlı olmaya zorlanmamalı; büyük interface'ler küçük, yeteneğe göre ayrılmış interface'lere bölünmeli. Örnek: Yazdır/Tara/Faks içeren `IYazici` yerine `IYazdirabilen`, `ITarayabilen`.

Backend'de: Sadece okuyan kodun yazma metotları da olan bir repository'ye bağlanmaması (`IOkuyucuRepository` / `IYaziciRepository`), CQRS'te okuma ve yazma tarafının ayrılması, .NET'te `IReadOnlyList<T>` ve `IList<T>` ayrımı. Birlikte değişen metotlar aynı interface'te kalabilir; her metoda ayrı interface aşırı parçalamadır.

</details>

### 16. ⭐ DIP, DI ve IoC arasındaki fark nedir?

<details>
<summary>Cevap</summary>

- **DIP (Dependency Inversion Principle):** Bir **prensip**. Üst seviye modül somut sınıfa değil soyutlamaya bağlı olmalı. Bağımlılığın **ne olduğuyla** ilgili.
- **DI (Dependency Injection):** Bir **teknik**. Bağımlılığı sınıfın içinde `new` ile oluşturmak yerine dışarıdan (genelde constructor ile) vermek. Bağımlılığın **nasıl geldiğiyle** ilgili.
- **IoC (Inversion of Control):** Daha genel bir **kavram**. Akışın/nesne oluşturmanın kontrolünü framework'e bırakmak. DI container, IoC'nin bir uygulamasıdır.

</details>

### 17. ⭐ Bu sınıf DI kullanıyor. DIP'e uyuyor mu?

```csharp
public class RaporServisi(SqlRaporRepository repo) { }
```

<details>
<summary>Cevap</summary>

Uymuyor. DI kullanıyor (bağımlılık dışarıdan geliyor) ama **somut sınıfa** bağlı. Veritabanı değişirse ya da testte sahte bir repository vermek istersen `RaporServisi` değişmek zorunda. Doğrusu: `IRaporRepository` interface'i yazmak, servisin ona bağlanması ve `AddScoped<IRaporRepository, SqlRaporRepository>()` kaydı. DI tek başına DIP demek değildir.

</details>

---

## C. Design pattern'ler

### 18. ⭐ Design pattern nedir? Türleri nelerdir?

<details>
<summary>Cevap</summary>

Sık karşılaşılan tasarım problemlerine kendini kanıtlamış, isim verilmiş çözüm kalıplarıdır; hazır kod değil tariftir ve ekip içinde ortak bir dil sağlar. En bilinen kaynak Gang of Four'un 23 pattern'i.

- **Creational (oluşturma):** Singleton, Factory, Builder
- **Structural (yapısal):** Decorator, Adapter, Facade
- **Behavioral (davranışsal):** Strategy, Observer, Mediator

Pattern gerçek bir problemi çözmek için kullanılır; gereksiz kullanımı kodu karmaşıklaştırır.

</details>

### 19. Şu durumlarda hangi pattern akla gelir?

1. Dış SMS kütüphanesinin metodu `SendSms(phone, text)`, senin kodun `IBildirimGonderici.Gonder(alici, mesaj)` bekliyor.
2. Sipariş verilince stok, muhasebe ve kargo modüllerinin haberi olmalı; sipariş modülü onları tanımamalı.
3. Kargo ücreti türlere göre farklı hesaplanıyor ve yeni türler eklenecek.
4. Karmaşık bir alt sistemin (stok, ödeme, fatura) önüne tek bir sade metot koymak istiyorsun.

<details>
<summary>Cevap</summary>

1. **Adapter** (priz adaptörü): `NetgsmAdapter : IBildirimGonderici` içeride `SendSms`'i çağırır.
2. **Observer** (C#'ta `event`, dağıtık sistemde event/mesaj yayınlama).
3. **Strategy**.
4. **Facade** (otel resepsiyonu).

</details>

### 20. ⭐ Thread-safe bir Singleton nasıl yazılır?

<details>
<summary>Cevap</summary>

Temel yapı: `private` constructor (dışarıdan `new` yazılamasın) + tek nesneyi tutan `static` alan + ona erişim sağlayan `static` property.

Basit `if (_ornek == null) _ornek = new ...` thread-safe değildir; iki thread aynı anda kontrolü geçip iki nesne oluşturabilir (check-then-act race condition). Çözümler:

```csharp
// Önerilen: Lazy<T> (lazy + thread-safe)
public sealed class Ayarlar
{
    private static readonly Lazy<Ayarlar> _ornek = new(() => new Ayarlar());
    public static Ayarlar Ornek => _ornek.Value;
    private Ayarlar() { }
}
```

Alternatifler: `static readonly` alan (CLR static başlatmayı thread-safe yapar, eager), ya da `lock` ile double-checked locking.

</details>

### 21. ⭐ Singleton neden anti-pattern sayılır? ASP.NET Core'da ne yapıyoruz?

<details>
<summary>Cevap</summary>

- Bağımlılık gizli kalır (`Ayarlar.Ornek` metodun ortasında kullanılır, constructor'da görünmez).
- Test edilemez, sahte bir nesne verilemez.
- Global durum oluşturur, somut sınıfa sıkı bağlılık yaratır (DIP ihlali).

ASP.NET Core'da tekliği sınıfa değil DI container'a bırakırız: `builder.Services.AddSingleton<IAyarlar, Ayarlar>()`. Container tek nesne oluşturur, herkese aynısını verir; bağımlılık constructor'da görünür ve testte değiştirilebilir.

</details>

### 22. ⭐ `AddSingleton` ile kaydedilmiş bir sınıfta `_istekSayisi++` var. Yoğun trafikte ne olur?

<details>
<summary>Cevap</summary>

Bütün istekler aynı nesneyi paylaştığı için **race condition** olur. `++` atomik değildir (oku, artır, yaz), bu yüzden artışlar kaybolur. Çözüm: `Interlocked.Increment(ref _istekSayisi)`. Birden fazla alanı birlikte değiştiriyorsan `lock` gerekir.

Kural: Singleton nesnede değişen bir durum varsa thread-safe olmalıdır. Bir de içine `DbContext` gibi Scoped bir servis alınmamalıdır (**captive dependency**: Scoped nesne singleton'ın ömrü boyunca yaşar ve birden fazla thread tarafından paylaşılır).

</details>

### 23. Lazy ve eager başlatma arasındaki fark nedir?

<details>
<summary>Cevap</summary>

- **Eager:** Nesne en başta oluşturulur, kullanılsa da kullanılmasa da. Başlangıç maliyeti var ama ilk kullanımda bekleme yok. (`static readonly` alan)
- **Lazy:** İlk kez ihtiyaç duyulduğunda oluşturulur. Kullanılmazsa maliyet yok, ilk kullanımda bekleme var. (`Lazy<T>`)

Aynı kavram EF Core'da da var: eager loading (`Include`) ve lazy loading (N+1 sorgu riski).

</details>

### 24. ⭐ Factory pattern nedir? .NET'te nerede karşına çıkar?

<details>
<summary>Cevap</summary>

Nesne oluşturma mantığını (hangi sınıf, hangi ayarlarla) tek bir yere toplamaktır. Kullanan kod "bana bir bildirim göndericisi ver" der, somut sınıfı ve oluşturma detaylarını bilmez. Restoranda "pizza" deyip mutfağa girmemek gibi.

.NET'te: DI container'ın kendisi büyük bir factory'dir; .NET 8'deki **keyed services** (`AddKeyedScoped` + `GetRequiredKeyedService(anahtar)`); `IHttpClientFactory` (HttpClient handler'larını havuzda yönetip socket exhaustion'ı önler), `ILoggerFactory`, `IDbContextFactory<T>`.

</details>

### 25. Aynı interface'in birden fazla uygulaması varsa DI'da çalışma zamanında hangisini kullanacağını nasıl seçersin?

<details>
<summary>Cevap</summary>

1. `IEnumerable<IBildirimGonderici>` enjekte edip bir özelliğe göre seçmek: `gondericiler.First(g => g.Tur == tur)`.
2. .NET 8+ **keyed services**: `AddKeyedScoped<IBildirimGonderici, SmsGonderici>("Sms")` ve `GetRequiredKeyedService<IBildirimGonderici>("Sms")` veya `[FromKeyedServices("Sms")]`.
3. Elle yazılmış `switch`'li bir factory sınıfı.

Normal tek uygulama için `AddScoped`/`AddTransient`/`AddSingleton` yeterlidir.

</details>

### 26. ⭐ Strategy pattern nedir? Factory'den farkı nedir?

<details>
<summary>Cevap</summary>

Strategy: Aynı işi yapmanın birden fazla yolu varsa her yolu ayrı bir sınıfa koyup hangisinin kullanılacağını çalışma zamanında seçebilmek. Navigasyonda "en hızlı / en kısa / ücretsiz yol" seçimi gibi. Kodda: `IKargoUcretHesaplayici` ve her firma için bir uygulama.

Fark:
- **Factory** "**hangi nesne** oluşturulsun?" sorusunu cevaplar (creational).
- **Strategy** "iş **nasıl yapılsın**?" sorusunu cevaplar (behavioral).

Genelde birlikte çalışırlar: Factory (veya keyed services) doğru stratejiyi verir, strateji işi yapar. Küçük stratejiler `Func<T, TResult>` ile de ifade edilebilir; LINQ'teki `OrderBy(x => x.Tarih)` de küçük bir stratejidir.

</details>

### 27. ⭐ Decorator pattern nedir? Backend'de nasıl kullanılır?

<details>
<summary>Cevap</summary>

Bir nesnenin sınıfını değiştirmeden, aynı interface'i uygulayan bir sarmalayıcıyla ona yeni davranış eklemek. Kahveye süt, şurup eklemek gibi: her ek kahveyi sarar, fiyatı içindekine ekler.

Yapı: Decorator interface'i **uygular**, içinde aynı interface'ten bir nesne **tutar**, işi ona **devreder** ve önüne/arkasına davranış ekler.

Backend'de: cache, loglama, retry, metrik ekleme (`CacheliUrunRepository : IUrunRepository`). Kayıt Scrutor'ın `services.Decorate<IUrunRepository, CacheliUrunRepository>()` metoduyla yapılabilir. Aynı mantık ASP.NET Core middleware'inde, MediatR pipeline behavior'larında ve `HttpClient`'ın `DelegatingHandler`'ında vardır.

</details>

### 28. Birden fazla decorator varsa hepsini ayrı ayrı mı çağırıyoruz?

<details>
<summary>Cevap</summary>

Hayır. DI en dıştaki decorator'ı verir: `new LogluRepo(new CacheliRepo(new SqlRepo(db)))`. Sen sadece en dıştakini çağırırsın; her katman işini yapıp içindekini çağırır, zincir kendiliğinden içeri doğru ilerler. Middleware ve MediatR behavior'ları da aynı şekilde çalışır.

</details>

### 29. ⭐ Ödeme API'si bazen geçici hata veriyor. Koda dokunmadan nasıl tekrar deneme eklersin? Nelere dikkat edersin?

<details>
<summary>Cevap</summary>

Kullanıcı cevap bekliyorsa: `RetryliOdemeServisi : IOdemeServisi` decorator'ı içteki servisi döngüyle birkaç kez çağırır, denemeler arasında bekler (artan bekleme, exponential backoff). Gerçek projede bunu elle yazmak yerine **Polly** / `Microsoft.Extensions.Http.Resilience` kullanırım (`AddStandardResilienceHandler()`: retry, timeout, circuit breaker).

İş arka planda yapılabiliyorsa: kuyruk + retry + **DLQ (dead letter queue)**.

Her iki durumda **idempotency**: İlk deneme başarılı olup cevap kaybolmuş olabilir; tekrar denemek iki kez ödeme alabilir. Her isteğe bir **idempotency key** eklenir, sağlayıcı aynı anahtarla gelen isteği tekrar işlemez.

</details>

### 30. ⭐ Repository pattern nedir, ne kazandırır?

<details>
<summary>Cevap</summary>

Veri erişim kodunu iş kurallarından ayırıp tek bir yerde toplamak; iş kodunun veriye bellekteki bir koleksiyon gibi erişmesini sağlamak. Kütüphane görevlisi gibi: Sen ne istediğini söylersin, nereden ve nasıl getirileceğini o bilir.

Kazançlar: SRP (iş kuralı ve veri erişimi ayrı), DIP (iş kodu `IMusteriRepository`'ye bağlı), test edilebilirlik (sahte repository ile veritabanısız test), sorguların tek yerde toplanması.

</details>

### 31. ⭐ Unit of Work nedir? Hangi sorunu çözer?

<details>
<summary>Cevap</summary>

Bir iş sırasında yapılan bütün değişiklikleri toplayıp tek seferde, tek transaction içinde kaydetmek: ya hepsi ya hiçbiri. Market sepeti gibi: ürünleri toplarsın, kasada bir kez ödersin.

Sorun: Her repository kendi `SaveChanges`'ini çağırırsa sipariş kaydedilip stok düşülemeyebilir, veri yarım kalır. UoW'de repository'ler sadece değişiklikleri işaretler, `uow.SaveChangesAsync()` hepsini tek transaction'da gönderir; hata olursa rollback yapılır. Bunun çalışması için repository'ler ve UoW aynı Scoped `DbContext`'i paylaşır.

Repository "neyi" kaydedeceğini bilir, UoW "ne zaman ve hep birlikte" kaydedileceğine karar verir.

</details>

### 32. Servis kodunda `SaveChangesAsync()` çağrısını unutursan ne olur?

<details>
<summary>Cevap</summary>

Hiçbir şey veritabanına yazılmaz ve **hata da alınmaz**. Değişiklikler sadece Change Tracker'da (bellekte) kalır; istek bitince Scoped DbContext dispose edilir ve değişiklikler sessizce kaybolur.

</details>

### 33. ⭐ EF Core kullanırken Repository ve Unit of Work yazmalı mıyız?

<details>
<summary>Cevap</summary>

EF Core bu pattern'leri zaten uygular: **`DbSet<T>` bir repository, `DbContext` bir unit of work**tür (Change Tracker + tek transaction'da `SaveChanges`).

**Generic repository** (`IRepository<T>` + `GetAll/Add/Update/Delete`) çoğu zaman gereksiz bir katmandır: DbSet'i yeniden sarar, `Include`, `AsNoTracking`, projeksiyon gibi EF özelliklerini kısıtlar; `IQueryable` döndürürse de soyutlama sızar.

Faydalı olduğu durumlar: aggregate'e özel, anlamlı metotları olan repository'ler (`KalemleriyleGetirAsync`, `BekleyenleriGetirAsync`), DDD, karmaşık sorguları tek yerde toplamak, birden fazla veri kaynağı. Küçük/orta projelerde ve CQRS'te birçok ekip handler'da doğrudan DbContext kullanır. Cevap: "Projeye ve ekibin kurallarına göre, gerekçesiyle seçerim." (ABP gibi framework'ler generic repository ile gelir.)

</details>

### 34. ⭐ Generic repository'deki `Task<List<T>> GetAllAsync()` neden performans açısından tehlikeli?

<details>
<summary>Cevap</summary>

`ToListAsync()` sorguyu o anda çalıştırır ve **bütün tabloyu belleğe çeker** (`SELECT * FROM ...`). Sonradan yazılan `Where`, `OrderBy`, `Take` SQL'e gitmez, LINQ to Objects olarak bellekte çalışır. 10 satır için 1 milyon satır çekilir, hepsi Change Tracker'a girer.

Kural: `ToList()` sorgunun bittiği noktadır; öncesi SQL'e gider, sonrası bellekte çalışır. Çözüm: ihtiyaca özel metot (`BekleyenleriGetirAsync(int adet)`), filtrenin `IQueryable` üzerinde SQL'e gitmesi. Ayrıca dışarıya değiştirilebilir liste vermemek için `IReadOnlyList<T>` döndürmek iyi bir pratiktir.

</details>

### 35. Birden fazla `SaveChanges` çağrısını (veya EF + Dapper'ı) aynı transaction'da nasıl toplarsın?

<details>
<summary>Cevap</summary>

Transaction'ı elle açarak:

```csharp
await using var tx = await db.Database.BeginTransactionAsync();
// ... birden fazla SaveChangesAsync / Dapper komutu (aynı bağlantı ve transaction ile)
await tx.CommitAsync();   // hata olursa commit edilmez, dispose'da rollback olur
```

</details>

---

## Senaryo soruları (kendi cümlelerinle anlat)

### 36. ⭐ "Projende hangi design pattern'leri kullandın?"

<details>
<summary>Cevap için ipucu</summary>

İsim saymak yerine **problem → pattern → sonuç** anlat. Örnek: "Ödeme yöntemleri arttıkça `if` zinciri büyüyordu. Her yöntemi `IOdemeYontemi` uygulayan ayrı bir sınıfa aldım (Strategy), doğru yöntemi keyed services ile seçtim (Factory). Yeni yöntem eklemek artık sadece yeni bir sınıf ve bir kayıt satırı demek (OCP). Ayrıca repository'lere decorator ile cache ekledim." Kendi lab projelerinden (dotnet-backend-lab, KargoApp) somut bir örnek hazırla.

</details>

### 37. "Kodunda SOLID'i nasıl uyguladın?"

<details>
<summary>Cevap için ipucu</summary>

Her harf için tek bir somut örnek ver: servisler constructor'dan interface alıyor (DIP), veri erişimi repository'de (SRP), yeni bildirim türü yeni sınıf (OCP), okuma ve yazma interface'leri ayrı (ISP). Ardından "abartmadım, değişmesi beklenmeyen yerlere soyutlama koymadım" diyerek dengeyi bildiğini göster.

</details>
