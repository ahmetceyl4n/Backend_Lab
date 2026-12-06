# 3. ASP.NET Core Temelleri: Mülakat Soruları

Önce sesli cevapla (mülakattaymış gibi, 30-60 saniye), sonra cevabı aç. ⭐ işaretliler en sık sorulanlar.

---

## A. Dependency injection ve yaşam süreleri

### 1. ⭐ Singleton, Scoped ve Transient arasındaki fark nedir?

<details>
<summary>Cevap</summary>

- **Singleton:** Uygulama boyunca tek nesne. İlk istendiğinde oluşturulur, uygulama kapanınca yok edilir. Bütün istekler paylaşır, bu yüzden thread-safe olmalı.
- **Scoped:** Her HTTP isteği için bir nesne. Aynı istekte onu isteyen herkes aynı nesneyi alır; istek bitince dispose edilir.
- **Transient:** Her enjekte edildiği yerde yeni bir nesne.

Restoran benzetmesi: mutfak (Singleton), masanın adisyonu (Scoped), peçete (Transient).

</details>

### 2. Aynı istekte iki farklı servis constructor'larında `Sepet` istiyor. `Sepet` Transient ise aynı nesneyi mi alırlar? Scoped ise?

<details>
<summary>Cevap</summary>

Transient: Farklı nesneler; birinin sepetine eklenen ürünü diğeri görmez. Scoped: Aynı nesne; ikisi aynı sepeti paylaşır. Farklı bir istekte ise Scoped'da da yeni bir nesne oluşur. "İstemek" constructor parametresi demektir; Transient metot çağrısı başına değil, enjekte edilme başına yeni nesne demektir.

</details>

### 3. Şu servisler için hangi yaşam süresini seçersin? (a) Token'dan okunan aktif kullanıcı bilgisi (b) Ülke listesini bellekte tutan cache (c) Alanı olmayan fiyat formatlayıcı

<details>
<summary>Cevap</summary>

(a) Scoped: bilgi isteğe ait; Singleton yapılırsa ilk kullanıcının bilgisi herkese görünür, güvenlik açığı olur. (b) Singleton (thread-safe yüklenmeli). (c) Transient ya da Singleton; durum tutmadığı için ikisi de olur.

</details>

### 4. ⭐ Captive dependency nedir? Nasıl çözülür?

<details>
<summary>Cevap</summary>

Uzun yaşayan bir servisin (Singleton) daha kısa yaşaması gereken bir servisi (Scoped/Transient) constructor'dan alıp hapsetmesidir. Singleton bir kez oluşturulduğu için içindeki DbContext de uygulama boyunca yaşar: thread-safe olmadığı için eşzamanlı isteklerde hata verir, Change Tracker şişer, veri bayatlar. Development'ta scope validation "Cannot consume scoped service from singleton" hatası verir; Production'da bu kontrol kapalıdır.

Çözüm: Servis Singleton olmak zorunda değilse Scoped yapmak. Zorundaysa (cache, `BackgroundService`) `IServiceScopeFactory` ile ihtiyaç anında scope açıp servisi oradan almak (`using var scope = factory.CreateScope();`) ya da `IDbContextFactory` kullanmak.

</details>

### 5. Bir `BackgroundService`'te scope'u `while` döngüsünün dışında, bir kez açarsan ne olur?

<details>
<summary>Cevap</summary>

Kod çalışır ama scope ve içindeki DbContext uygulama kapanana kadar yaşar: captive dependency'nin aynısı. Change Tracker her turda büyür, veri bayatlayabilir, bir turdaki hatalı değişiklikler sonraki turlara taşınır. Scope'un ömrü bir iş birimi olmalı: her turun başında açılıp sonunda kapanmalı.

</details>

### 6. `SemaphoreSlim(1, 1)` ve `SemaphoreSlim(3, 3)` ne anlama gelir? Neden `lock` yerine kullanılır?

<details>
<summary>Cevap</summary>

İlk sayı başlangıçtaki boş yer, ikincisi en fazla yer. `(1, 1)` aynı anda tek kişi (kilit gibi), `(3, 3)` aynı anda en fazla üç kişi (paralelliği sınırlar). `await WaitAsync()` ile girilir, `finally` içinde `Release()` ile çıkılır. `lock` bloğunun içinde `await` yazılamaz; `SemaphoreSlim` async kodla çalışır. `(0, 1)` başlangıçta kapalı bir kapıdır ve sinyal olarak kullanılır.

</details>

---

## B. Pipeline, middleware ve filter

### 7. ⭐ Request pipeline ve middleware nedir?

<details>
<summary>Cevap</summary>

Gelen isteğin endpoint'e ulaşmadan önce sırayla geçtiği bileşenler zincirine pipeline, her bileşene middleware denir. Her middleware `HttpContext` ve `next` alır; `next`'ten önceki kod istek gelirken, sonraki kod cevap dönerken çalışır (dönüşte ters sıra). Zincir uygulama açılırken bir kez kurulur; `next` sıradaki halkayı tutan bir `RequestDelegate`'tir. Decorator pattern'in mantığıyla çalışır.

</details>

### 8. Short-circuit nedir? Kararı kim verir?

<details>
<summary>Cevap</summary>

Bir middleware'in `next`'i çağırmayıp cevabı kendisi yazması; ondan sonraki halkalar (endpoint dahil) çalışmaz. Kararı middleware'in içindeki düz bir `if` verir: koşul sağlanmıyorsa `StatusCode` + cevap yazılır ve `return` ile çıkılır. Örnekler: authentication/authorization (401/403), rate limiting (429), static files. Middleware'in kendi kodu yarıda kesilmez; sadece sonrakiler çalışmaz.

</details>

### 9. `Use`, `Run` ve `Map` arasındaki fark nedir?

<details>
<summary>Cevap</summary>

`Use`: sıradakini (`next`) çağırabilen normal middleware. `Run`: zinciri bitirir, `next` parametresi yoktur; sonrasındaki hiçbir şey çalışmaz. `Map`: isteğin adresine göre pipeline'ı dallandırır. (Endpoint tanımlayan `MapGet`/`MapPost` farklı şeydir; sadece adres tablosuna kayıt ekler.)

</details>

### 10. ⭐ Middleware sırası neden önemli? Örnek ver.

<details>
<summary>Cevap</summary>

İstek middleware'lerden yazıldıkları sırayla geçer. Exception handler en başta olmalı ki içerideki her şeyi sarsın; içeride bir yerdeyse ondan önce gelenlerin hatalarını yakalayamaz. Authentication, authorization'dan önce olmalı; ters sırada kullanıcı henüz tanınmadığı için herkes 401 alır. Kullanıcı bilgisini loglayan bir middleware authentication'dan önce olursa `User` boş görünür. Statik dosyalar gibi ucuz ve reddedecek işler erkenden yapılır.

</details>

### 11. Middleware sınıfının constructor'ına DbContext alırsan ne olur? Doğrusu ne?

<details>
<summary>Cevap</summary>

Middleware sınıfı uygulama açılırken bir kez oluşturulur, fiilen Singleton gibi yaşar; constructor'daki DbContext captive dependency olur. Scoped servisler `InvokeAsync(HttpContext context, AppDbContext db)` parametresi olarak alınır; her istekte o isteğin scope'undan doldurulur. Constructor'a sadece Singleton'lar (`ILogger`, `IOptions`) alınır.

</details>

### 12. `RequestDelegate` nedir? Bir interface mi?

<details>
<summary>Cevap</summary>

Interface değil, bir delegate tipi: `public delegate Task RequestDelegate(HttpContext context);` `HttpContext` alıp `Task` döndüren bir metodu tutar. Middleware'deki `next` budur; `await next(context)` sıradaki halkanın metodunu çağırır. Pipeline birbirini çağıran delegate'lerden oluşur.

</details>

### 13. ⭐ Middleware ile filter arasındaki fark nedir? Hangisini ne zaman kullanırsın?

<details>
<summary>Cevap</summary>

Middleware pipeline'da, hangi action'ın çalışacağı belli olmadan çalışır; her isteği görür ama sadece `HttpContext`'e erişir. Filter MVC'nin içinde, routing ve model binding'den sonra çalışır; action'ı, hazır parametreleri (`ActionArguments`), `ModelState`'i ve sonucu görür, global ya da controller/action bazında takılabilir.

Her istekte ve içerikten bağımsız işler (hata yakalama, loglama, correlation id) → middleware. Action bilgisi gerekiyorsa ya da sadece bazı endpoint'lerde (audit log, transaction, action'a özel kontrol) → filter.

</details>

### 14. Filter türleri ve çalışma sırası nedir? Farkında olmadan kullandığın filter'lar hangileri?

<details>
<summary>Cevap</summary>

Authorization → resource → (model binding) → action → (action çalışır) → exception → result. `[Authorize]` bir authorization filter'dır; `[ApiController]`'ın geçersiz modelde otomatik 400 dönmesi bir action filter ile yapılır; `[ResponseCache]` da bir filter'dır. Minimal API'de MVC filter'ları yerine endpoint filter (`IEndpointFilter`) kullanılır.

</details>

---

## C. Routing, controller, model binding ve validation

### 15. `[HttpGet("{id}")]` ve `[HttpGet("bekleyenler")]` aynı controller'da. `GET .../bekleyenler` hangisine gider? `{id:int}` ne değiştirir?

<details>
<summary>Cevap</summary>

`bekleyenler`'e gider; birebir yazılmış parça parametreden önceliklidir, action'ların kod sırası fark etmez. `{id:int}` bu isteği değiştirmez ama `.../abc` gibi bir adreste fark yaratır: kısıt yoksa `Getir` eşleşir ve dönüşüm hatasıyla 400 döner; kısıt varsa hiçbir şey eşleşmez ve 404 döner. Kısıtlar eşleştirme içindir, doğrulama için değil.

</details>

### 16. Controller ile minimal API arasındaki fark nedir?

<details>
<summary>Cevap</summary>

Controller: `ControllerBase`'ten türeyen sınıf, attribute routing, MVC filter'ları, `[ApiController]` davranışları. Minimal API: .NET 6+, endpoint doğrudan lambda (`app.MapGet`), `MapGroup` ile gruplama, daha az kod ve MVC katmanı olmadığı için biraz daha hızlı; filter yerine endpoint filter. Mevcut projelerin çoğu controller'lı, yeni projelerde minimal API yaygınlaşıyor.

</details>

### 17. `[ApiController]` attribute'u ne sağlar?

<details>
<summary>Cevap</summary>

Model geçersizse action çalışmadan otomatik 400 (ValidationProblemDetails), parametre kaynaklarının tahmin edilmesi (sınıf → body, route'ta geçen → route, diğer basit tipler → query), attribute routing zorunluluğu ve hata cevaplarında ProblemDetails formatı.

</details>

### 18. ⭐ Model binding nedir? Veri isteğin hangi kısımlarından gelir?

<details>
<summary>Cevap</summary>

İstekteki metin verilerini action parametrelerine koyup doğru tipe çeviren mekanizma. Route (`[FromRoute]`, hangi kayıt), query (`[FromQuery]`, filtre/sayfalama/sıralama), body (`[FromBody]`, JSON veri), header (`[FromHeader]`, istek hakkında bilgi), form (`[FromForm]`, dosya), DI (`[FromServices]`). Body bir akış olduğu ve bir kez okunabildiği için bir action'da en fazla bir `[FromBody]` olur.

</details>

### 19. `GET /api/urunler?kategori=kitap&sayfa=2` için değerleri nasıl alırsın? `[FromBody] UrunFiltre filtre` neden olmaz?

<details>
<summary>Cevap</summary>

Değerler query'de: `Listele(string? kategori, int sayfa = 1)` ya da `Listele([FromQuery] UrunFiltre filtre)` (sınıf olduğu için `[FromQuery]` şart). GET isteklerinde body olmaz; `[FromBody]` boş gövdeyi okumaya çalışır ve istek reddedilir.

</details>

### 20. Header nedir? Sık kullanılan header'lara örnek ver.

<details>
<summary>Cevap</summary>

İsteğin içeriği değil, istek hakkındaki bilgiler (`Ad: Değer`). İstek: `Authorization: Bearer <token>`, `Content-Type`, `Accept`, `Accept-Language`, `Idempotency-Key`, `X-Correlation-Id`. Cevap: `Location` (201'de yeni kaydın adresi), `Retry-After` (429), `Cache-Control`. `Authorization` header'ını genelde kendin okumazsın; authentication middleware'i okur ve `User`'ı doldurur.

</details>

### 21. ⭐ ASP.NET Core'da validation nasıl yapılır? Input validation ile iş kuralı arasındaki fark nedir?

<details>
<summary>Cevap</summary>

Data annotations (`[Required]`, `[Range]`, `[EmailAddress]`) ya da FluentValidation (kurallar ayrı sınıfta, SRP, test edilebilir). Hatalar `ModelState`'e düşer; `[ApiController]` varsa otomatik 400 döner, yoksa `if (!ModelState.IsValid)` ile kontrol edilir. Minimal API'de .NET 10 ile `AddValidation()` geldi.

Input validation verinin şeklini kontrol eder, sadece gelen veriye bakılır (boş mu, format, sınır) → 400. İş kuralı sistemin durumuna göre karar verir, veritabanına bakmak gerekir (stok, kupon kullanılmış mı) → servis/domain, 409 ya da 422. Eşzamanlı isteklere karşı iş kuralları veritabanı kısıtlarıyla (unique constraint) da korunmalıdır.

</details>

---

## D. Configuration, Options ve logging

### 22. ⭐ ASP.NET Core'da configuration nereden okunur? Öncelik sırası nedir?

<details>
<summary>Cevap</summary>

`appsettings.json` → `appsettings.{Ortam}.json` → user secrets (sadece Development) → environment variables → komut satırı. Sonra gelen öncekini ezer. Ortam `ASPNETCORE_ENVIRONMENT` ile belirlenir, verilmezse Production'dır. Docker'da iç içe alanlar `__` ile verilir (`Odeme__TimeoutSaniye=30`). Örneğin appsettings'te 10, Production dosyasında 20, environment variable'da 30 varsa 30 okunur.

</details>

### 23. Secret'lar (şifre, JWT anahtarı) nerede tutulur?

<details>
<summary>Cevap</summary>

`appsettings.json`'da değil; o dosya repoya girer. Geliştirmede `dotnet user-secrets` (projenin dışında, kendi bilgisayarında), canlıda environment variable ya da Azure Key Vault gibi bir secret store.

</details>

### 24. ⭐ Options pattern nedir? `IOptions`, `IOptionsSnapshot` ve `IOptionsMonitor` farkı nedir?

<details>
<summary>Cevap</summary>

Bir ayar bölümünü tipli bir sınıfa bağlayıp DI ile kullanmak: `AddOptions<T>().Bind(...).ValidateDataAnnotations().ValidateOnStart()`. Sihirli metinleri ortadan kaldırır, hatalı ayarı açılışta yakalar (fail fast) ve test edilebilir.

- `IOptions<T>`: Singleton, değeri bir kez okur, sonraki değişiklikleri görmez.
- `IOptionsSnapshot<T>`: Scoped, her istekte yeniden okur; Singleton servislere alınamaz (captive dependency).
- `IOptionsMonitor<T>`: Singleton, `CurrentValue` ile her zaman güncel, `OnChange` ile haber verir; Singleton servislerde ve `BackgroundService`'te kullanılır.

</details>

### 25. Eager ve lazy farkı nedir? .NET'te nerelerde karşına çıkar?

<details>
<summary>Cevap</summary>

Eager: hemen, en başta oluşturulur, kullanılsa da kullanılmasa da. Lazy: ilk ihtiyaç anında oluşturulur, kullanılmazsa hiç. Örnekler: Singleton'da `static readonly` (eager) ve `Lazy<T>` (lazy); `IOptions` (ilk kullanımda okunur); LINQ deferred execution; EF Core'da eager loading (`Include`) ve lazy loading (N+1 riski).

</details>

### 26. ⭐ Structured logging nedir? Şu satırın sorunu ne: `logger.LogInformation($"Sipariş {id} oluşturuldu");`

<details>
<summary>Cevap</summary>

String interpolation düz metin üretir; `id` ayrı bir alan olarak gitmez ve log sisteminde sorgulanamaz. Doğrusu message template: `logger.LogInformation("Sipariş {SiparisId} oluşturuldu", id);` Değer ayrı bir alan olarak gider (Seq/Elasticsearch'te `SiparisId = 42` diye aranabilir) ve seviye kapalıysa metin hiç oluşturulmaz.

</details>

### 27. Log seviyeleri nelerdir? Neyi asla loglamazsın?

<details>
<summary>Cevap</summary>

Trace, Debug, Information, Warning, Error, Critical; minimum seviye `Logging:LogLevel` ile ayarlanır (genelde canlıda Information/Warning). Şifre, token, kart numarası ve gereksiz kişisel veri (TC kimlik, telefon) loglanmaz; mümkünse e-posta yerine kullanıcı Id'si loglanır.

</details>

### 28. ⭐ `throw ex;` ile `throw;` arasındaki fark nedir? `LogError(ex, ...)` neden `ex.Message`'dan iyidir?

<details>
<summary>Cevap</summary>

`throw ex;` exception'ı yeni bir hata gibi fırlatır ve stack trace o satırdan yeniden başlar; hatanın gerçek yeri kaybolur. `throw;` yakalanan hatayı olduğu gibi fırlatır, orijinal stack trace korunur. Sarmalamak istersen `throw new XException("...", ex);` (orijinal InnerException olarak kalır).

`ex.Message` tek bir cümledir, nerede olduğunu söylemez. `LogError(ex, "...")` exception nesnesinin tamamını (tip, mesaj, stack trace, inner exception'lar) kaydeder.

</details>

---

## E. Hata yönetimi ve rate limiting

### 29. ⭐ ASP.NET Core'da global exception handling nasıl yapılır?

<details>
<summary>Cevap</summary>

.NET 8+'da `IExceptionHandler` uygulayan bir sınıf, `AddExceptionHandler<T>()` + `AddProblemDetails()` ve pipeline'ın en başında `app.UseExceptionHandler()`. Handler exception tipine göre durum kodunu belirler (bulunamadı → 404, iş kuralı → 409, beklenmeyen → 500) ve cevabı ProblemDetails formatında yazar. Arka planda `UseExceptionHandler` `next`'i try/catch ile saran bir middleware'dir ve sadece kendisinden sonrakileri yakalayabilir. Böylece action'larda try/catch tekrarı ve tutarsız hata formatları ortadan kalkar.

</details>

### 30. ProblemDetails nedir?

<details>
<summary>Cevap</summary>

HTTP API hata cevapları için standart format (RFC 9457, eski adıyla 7807): `type`, `title`, `status`, `detail`, `instance` ve ek alanlar (`traceId`, validation'da `errors`). İstemci bütün hataları tek bir şekilde okuyabilir.

</details>

### 31. ⭐ Canlıda beklenmeyen bir hata (500) oluştuğunda istemciye ne dönmeli?

<details>
<summary>Cevap</summary>

Genel bir mesaj ve `traceId`; exception mesajı ve stack trace gönderilmez, çünkü sistemin içi (veritabanı, tablo, kütüphane) hakkında saldırgana bilgi verir. Ayrıntılar loglanır; destek ekibi `traceId` ile logda hatayı bulur.

</details>

### 32. Beklenen iş hataları için exception mı kullanırsın, Result mı?

<details>
<summary>Cevap</summary>

İkisi de kullanılır. Beklenmeyen durumlar için exception + global handler. Beklenen iş sonuçları (stok yok, kupon kullanılmış) için birçok ekip Result pattern tercih eder: exception fırlatmak görece pahalıdır ve akışı gizler. Özel exception tipleri + handler'da durum koduna çevirme de yaygın ve kabul edilir; önemli olan ekip içinde tutarlılık.

</details>

### 33. ⭐ Rate limiting nedir? Algoritmaları nelerdir?

<details>
<summary>Cevap</summary>

Bir istemcinin belirli sürede yapabileceği istek sayısını sınırlamak; aşılınca 429 + `Retry-After`. Fixed window (sabit dilim, sınır anında iki katı patlama riski), sliding window ("son N saniye", daha düzgün), token bucket (kova sabit hızla dolar, kısa patlamalara izin verir, ortalamayı sınırlar), concurrency (aynı anda en fazla N istek, SemaphoreSlim mantığı). .NET 7+'da `AddRateLimiter` + `UseRateLimiter` + `[EnableRateLimiting]`.

</details>

### 34. Login endpoint'ini brute force'a karşı nasıl korursun?

<details>
<summary>Cevap</summary>

Düşük ve katı bir limit (fixed ya da sliding window; token bucket biriken jetonlarla bir anda çok deneme hakkı verir), partition anahtarı olarak IP ya da daha iyisi IP + denenen kullanıcı adı (login sırasında kullanıcı Id'si henüz yok). Ek olarak birkaç başarısız denemeden sonra hesabı geçici kilitlemek (Identity lockout) ve CAPTCHA.

</details>

### 35. ⭐ Rate limiting'de iki yaygın tuzak nedir?

<details>
<summary>Cevap</summary>

1. Partition yoksa limit bütün kullanıcılar için tek bir sayaçtır: "dakikada 5" toplam 5 demektir; normal kullanıcılar 429 alır, bir saldırgan herkesi engelleyebilir. Kullanıcı/IP başına `RateLimitPartition` gerekir.
2. Hazır limiter'ın sayaçları her uygulama kopyasının kendi belleğindedir; 3 kopyada "dakikada 100" fiilen 300 olur. Dağıtık limit için Redis tabanlı sayaç ya da gateway seviyesinde limit (YARP, Nginx, API Management) gerekir.

</details>

---

## Senaryo soruları

### 36. "Bir HTTP isteği ASP.NET Core uygulamasına geldiğinde baştan sona neler olur?"

<details>
<summary>Cevap için ipucu</summary>

Kestrel isteği alır ve `HttpContext` oluşturur → istek için bir DI scope açılır → middleware'ler sırayla çalışır (exception handler, HTTPS yönlendirme, routing ile endpoint seçimi, authentication ile `User`, authorization, rate limiting, kendi middleware'lerin) → MVC'de filter'lar ve model binding/validation → action çalışır, servisler ve DbContext scope'tan gelir → sonuç JSON'a çevrilir → cevap middleware'lerden ters sırayla geçer → scope dispose edilir. Bu soruyu kendi projenin `Program.cs`'i üzerinden anlatabilmek çok güçlü bir cevaptır.

</details>

### 37. "Projende hangi ASP.NET Core özelliklerini kullandın?"

<details>
<summary>Cevap için ipucu</summary>

Kendi projenden somut örnek ver: hangi servisleri hangi yaşam süresiyle kaydettin ve neden, bir middleware ya da global exception handler yazdın mı, Options pattern ile hangi ayarları bağladın, validation'ı nasıl yaptın. "Problem → çözüm → neden" sırasıyla anlat.

</details>
