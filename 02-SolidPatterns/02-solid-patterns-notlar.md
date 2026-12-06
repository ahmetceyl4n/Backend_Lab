# 2. SOLID ve Design Pattern'ler: Notlar

Bu dosya 2. konunun birleşik notudur: her parçanın anlatımı, günlük hayattan benzetmeleri, kod örnekleri, 💡 mülakat notları ve alıştırmalar (cevaplar gizli; önce kendin cevapla, sonra aç).

**İçindekiler**

- **A. OOP temelleri**
  1. OOP'nin dört prensibi (+ overload/override, abstract/virtual/new, zengin/anemik model, DI'ın arka planı)
  2. Composition over inheritance
- **B. SOLID**
  3. S: Single Responsibility
  4. O: Open/Closed (+ polymorphism adım adım)
  5. L: Liskov Substitution
  6. I: Interface Segregation
  7. D: Dependency Inversion (+ DIP / DI / IoC farkı)
- **C. Design pattern'ler**
  8. Design pattern nedir, türleri (Builder, Adapter, Facade, Observer)
  9. Singleton (+ lazy/eager, Interlocked, captive dependency)
  10. Factory (+ keyed services, IHttpClientFactory)
  11. Strategy (+ Strategy ile Factory farkı)
  12. Decorator (+ retry, idempotency, Polly)
  13. Repository ve Unit of Work (+ EF Core ilişkisi, GetAll tuzağı)
- **Tekrar için tek sayfalık özet** (en sonda)

---

## 1. parça: OOP'nin dört prensibi

OOP (Object-Oriented Programming, nesne yönelimli programlama), kodu **verisini ve o veri üzerinde çalışan davranışı bir arada tutan nesneler** olarak düzenleme yaklaşımı. Dört prensibi var. Mülakatta genelde "OOP'nin prensiplerini örnekle anlat" diye sorulur; ezber tanım değil **örnek** bekleniyor.

### 1. Encapsulation (kapsülleme)

**Nesnenin verisini dışarıdan korumak; ona sadece kontrollü yollarla erişilmesini sağlamak.**

Kötü örnek, her şey açık:

```csharp
public class Kargo
{
    public string Durum = "Hazırlanıyor";   // herkes istediği gibi değiştirebilir
}

kargo.Durum = "Teslim";   // kargo daha yola çıkmadan "teslim edildi"
kargo.Durum = "asdasd";   // anlamsız bir değer
```

Kuralı kim koruyacak? Hiç kimse. Kargonun durumunu değiştiren her yerde "bu geçiş geçerli mi?" kontrolünü ayrı ayrı yazmak zorunda kalırsın ve biri mutlaka unutur.

İyi örnek, veri korunuyor, değişiklik sadece metotlarla:

```csharp
public class Kargo
{
    public string Durum { get; private set; } = "Hazırlanıyor";   // dışarıdan okunur, değiştirilemez

    public void YolaCikar()
    {
        if (Durum != "Hazırlanıyor")
            throw new InvalidOperationException("Sadece hazırlanan kargo yola çıkabilir");
        Durum = "Yolda";
    }

    public void TeslimEt()
    {
        if (Durum != "Yolda")
            throw new InvalidOperationException("Sadece yoldaki kargo teslim edilebilir");
        Durum = "Teslim";
    }
}

kargo.Durum = "Teslim";   // DERLEME HATASI: set private
kargo.TeslimEt();         // kural kontrol ediliyor
```

Artık kuralı tek bir yer, `Kargo`'nun kendisi koruyor. Dışarıdaki kod kargoyu geçersiz bir duruma sokamaz.

Encapsulation'ın araçları **erişim belirleyicileri**:

| Belirleyici | Kim erişebilir? |
| --- | --- |
| `public` | Herkes |
| `private` | Sadece sınıfın kendisi |
| `protected` | Sınıfın kendisi ve alt sınıfları |
| `internal` | Aynı proje (assembly) içindeki herkes |
| `protected internal` | Aynı proje ya da alt sınıflar |
| `private protected` | Aynı projedeki alt sınıflar |

Bir de **property**: `public string Durum { get; private set; }` gibi. Dışarıya alan (field) yerine property açmak, okuma ve yazmayı ayrı ayrı kontrol etmeni sağlar.

### 2. Inheritance (kalıtım)

**Bir sınıfın başka bir sınıfın özelliklerini ve davranışlarını devralması.** "Koli bir Gönderidir" ilişkisi (is-a).

```csharp
public class Gonderi
{
    public string TakipNo { get; } = Guid.NewGuid().ToString("N")[..10];
    public DateTime OlusturmaTarihi { get; } = DateTime.UtcNow;
}

public class Koli : Gonderi
{
    public decimal AgirlikKg { get; init; }
}

var koli = new Koli { AgirlikKg = 4 };
Console.WriteLine(koli.TakipNo);   // Gonderi'den devraldı
```

- Ortak kod bir kez yazılır.
- C#'ta bir sınıf **yalnızca bir** sınıftan türeyebilir (ama birden fazla interface uygulayabilir).
- Kalıtım güçlü ama tehlikeli bir araç. Alt sınıf, üst sınıfa sıkı sıkıya bağlanır; üst sınıftaki bir değişiklik bütün alt sınıfları etkiler. Bunu 2. parçada, "composition over inheritance"ta göreceğiz.

### 3. Polymorphism (çok biçimlilik)

**Aynı çağrının, nesnenin gerçek tipine göre farklı davranması.**

```csharp
public abstract class Gonderi
{
    public abstract decimal UcretHesapla();
}

public class Koli : Gonderi
{
    public decimal AgirlikKg { get; init; }
    public override decimal UcretHesapla() => AgirlikKg * 12.5m;
}

public class Evrak : Gonderi
{
    public override decimal UcretHesapla() => 30m;
}

List<Gonderi> gonderiler = new() { new Koli { AgirlikKg = 4 }, new Evrak() };

foreach (var g in gonderiler)
    Console.WriteLine(g.UcretHesapla());   // 50, 30
```

`foreach` içinde hep aynı satır çalışıyor: `g.UcretHesapla()`. Değişkenin tipi `Gonderi`; ama koli için kolinin, evrak için evrakın metodu çalışıyor. Hangi metodun çalışacağına **çalışma zamanında**, nesnenin gerçek tipine bakılarak karar veriliyor.

Bunun faydası: Yeni bir gönderi türü eklediğinde (palet gibi) bu `foreach`'e dokunmana gerek yok; `Palet : Gonderi` yazman yeterli. SOLID'deki Open/Closed prensibi tam olarak buna dayanıyor.

Mülakatta polymorphism'in **iki türü** sorulabilir:

| | Compile-time (derleme zamanı) | Runtime (çalışma zamanı) |
| --- | --- | --- |
| Nasıl? | **Method overloading**: aynı isimde, farklı parametreli metotlar | **Method overriding**: `virtual`/`abstract` + `override` |
| Karar ne zaman verilir? | Derlerken, parametrelere bakarak | Çalışırken, nesnenin gerçek tipine bakarak |
| Örnek | `Hesapla(int)`, `Hesapla(decimal)` | `Koli.UcretHesapla()`, `Evrak.UcretHesapla()` |

Overloading örneği:

```csharp
public class FiyatHesaplayici
{
    public decimal Hesapla(decimal agirlik) => agirlik * 12.5m;
    public decimal Hesapla(decimal agirlik, string sehir) => Hesapla(agirlik) + (sehir == "İstanbul" ? 20 : 0);
}
```

Asıl "polymorphism" denince genelde runtime olanı, yani override kastedilir.

### 4. Abstraction (soyutlama)

**Karmaşıklığı gizleyip sadece gerekeni göstermek. "Ne yaptığını" göster, "nasıl yaptığını" gizle.**

Araba benzetmesi: Direksiyon, gaz ve fren pedalı var. Motorun içinde ne olduğunu bilmeden araba kullanırsın. Pedallar soyutlama.

```csharp
public interface IBildirimGonderici
{
    Task GonderAsync(string alici, string mesaj);
}

public class KargoServisi(IBildirimGonderici bildirim)
{
    public async Task TeslimEt(Kargo kargo)
    {
        kargo.TeslimEt();
        await bildirim.GonderAsync(kargo.AliciTelefon, "Kargonuz teslim edildi");
        // SMS mi, e-posta mı, hangi sağlayıcı, nasıl bağlanıyor? KargoServisi bilmiyor, bilmesi de gerekmiyor.
    }
}
```

`KargoServisi` sadece "bildirim gönderilebilir" olduğunu biliyor. SMS sağlayıcısının API'si, kimlik bilgileri, hata durumunda tekrar deneme... hepsi gizli. Araçları: interface ve abstract class.

### Encapsulation ile abstraction farkı

Mülakatta sık sorulur, çünkü ikisi birbirine benziyor:

- **Encapsulation** veriyi **korur**: "Bu veriye dışarıdan dokunamazsın, sadece benim metotlarımla değiştirebilirsin." Odağı **içeride**: veri güvenliği, geçerli durumun korunması.
- **Abstraction** karmaşıklığı **gizler**: "Nasıl yaptığımı bilmene gerek yok, sadece ne yaptığımı bil." Odağı **dışarıda**: kullanıcıya sade bir yüz göstermek.

Araba benzetmesiyle: Motorun bir kapağın altında olması ve onu sadece servisin açabilmesi **encapsulation**. Sürücüye motor yerine sadece pedalları göstermek **abstraction**.

### 💡 Mülakat notu: OOP'nin dört prensibi

- **Encapsulation (kapsülleme):** Nesnenin verisini dışarıdan korumak ve sadece kontrollü yollarla (metotlar, property'ler) değiştirilmesini sağlamak. Kurallar tek bir yerde, nesnenin içinde korunur; nesne geçersiz bir duruma sokulamaz. Araçlar: erişim belirleyicileri (`private`, `protected`, `internal`, `public`) ve property'ler (`{ get; private set; }`).
- **Inheritance (kalıtım):** Bir sınıfın başka bir sınıfın üyelerini devralması ("Koli bir Gönderidir"). Ortak kod bir kez yazılır. C#'ta tek sınıftan kalıtım vardır. Alt sınıfı üst sınıfa sıkıca bağladığı için dikkatli kullanılmalıdır.
- **Polymorphism (çok biçimlilik):** Aynı çağrının nesnenin gerçek tipine göre farklı davranması. Runtime polymorphism `virtual`/`abstract` + `override` ile yapılır, çalışırken nesnenin gerçek tipine göre karar verilir. Compile-time polymorphism method overloading'dir (aynı isim, farklı parametreler), derlerken karar verilir. Yeni bir tür eklemek mevcut kodu değiştirmeyi gerektirmez.
- **Abstraction (soyutlama):** Karmaşıklığı gizleyip sadece gerekeni göstermek; "ne yaptığını" göster, "nasıl yaptığını" gizle. Araçları interface ve abstract class.

**Encapsulation ile abstraction farkı:** Encapsulation veriyi korur (odak içeride: geçerli durumun korunması); abstraction karmaşıklığı gizler (odak dışarıda: sade bir arayüz). Araba benzetmesi: motor kapağının kilitli olması encapsulation, sürücüye sadece pedalları göstermek abstraction.

```csharp
public class Kargo
{
    public string Durum { get; private set; } = "Hazırlanıyor";   // encapsulation

    public void TeslimEt()
    {
        if (Durum != "Yolda")
            throw new InvalidOperationException("Sadece yoldaki kargo teslim edilebilir");
        Durum = "Teslim";
    }
}
```

### Ek: Overloading ile overriding farkı

#### Overloading: aynı isim, farklı parametreler

**Aynı sınıfta, aynı isimde ama parametreleri farklı birden fazla metot yazmak.**

```csharp
public class FiyatHesaplayici
{
    public decimal Hesapla(decimal agirlik)
        => agirlik * 12.5m;

    public decimal Hesapla(decimal agirlik, string sehir)
        => agirlik * 12.5m + (sehir == "İstanbul" ? 20 : 0);

    public decimal Hesapla(Kargo kargo)
        => kargo.AgirlikKg * 12.5m;
}

var h = new FiyatHesaplayici();
h.Hesapla(4m);                // 1. metot
h.Hesapla(4m, "İstanbul");    // 2. metot
h.Hesapla(kargo);             // 3. metot
```

Üç metodun adı da `Hesapla`, ama aslında üç **farklı** metot. Hangisinin çağrılacağına **derleyici** karar verir: verdiğin parametrelere bakar, uyanı seçer. Bu karar kod derlenirken verilir; program çalışırken değişmez. Bu yüzden **compile-time polymorphism** denir.

Sadece dönüş tipini değiştirerek overload yapamazsın. `int Hesapla(decimal)` ve `decimal Hesapla(decimal)` derleme hatası verir, çünkü çağırırken derleyici hangisini istediğini anlayamaz.

`Console.WriteLine` buna günlük bir örnek: `WriteLine(int)`, `WriteLine(string)`, `WriteLine(bool)`... onlarca overload var.

#### Overriding: alt sınıfın, üst sınıfın metodunu değiştirmesi

**Alt sınıfın, üst sınıftaki `virtual` ya da `abstract` bir metodu aynı imzayla yeniden yazması.**

```csharp
public class Gonderi
{
    public virtual decimal UcretHesapla() => 20m;   // varsayılan
}

public class Koli : Gonderi
{
    public decimal AgirlikKg { get; init; }
    public override decimal UcretHesapla() => AgirlikKg * 12.5m;   // değiştirdi
}

Gonderi g = new Koli { AgirlikKg = 4 };   // değişkenin tipi Gonderi, nesne Koli
Console.WriteLine(g.UcretHesapla());      // 50: Koli'nin metodu çalıştı
```

Değişkenin tipi `Gonderi` olduğu halde `Koli`'nin metodu çalıştı. Hangi metodun çalışacağına program **çalışırken**, nesnenin **gerçek tipine** bakılarak karar veriliyor. Bu yüzden **runtime polymorphism** denir.

#### Yan yana

| | Overloading | Overriding |
| --- | --- | --- |
| Ne? | Aynı isimde, farklı parametreli metotlar | Alt sınıfın üst sınıf metodunu yeniden yazması |
| Nerede? | Aynı sınıfta (ya da miras alınanlarla birlikte) | Üst sınıf ile alt sınıf arasında |
| İmza | **Farklı** parametreler | **Aynı** imza |
| Anahtar kelime | Yok | Üstte `virtual`/`abstract`, altta `override` |
| Kim karar verir? | Derleyici, derleme zamanında | Program, çalışma zamanında |
| Neye bakarak? | Parametrelerin **tanımlı** tiplerine | Nesnenin **gerçek** tipine |
| Diğer adı | Compile-time polymorphism | Runtime polymorphism |

#### Mülakatta seni öne çıkaracak tuzak

Az önce `IEnumerable` konusunda gördüğümüz kural burada da geçerli: **Overloading'de derleyici değişkenin tanımlı tipine bakar, nesnenin gerçek tipine değil.**

```csharp
public class Yazici
{
    public void Yaz(Gonderi g) => Console.WriteLine("Gönderi yazıldı");
    public void Yaz(Koli k)    => Console.WriteLine("Koli yazıldı");
}

Gonderi g = new Koli();
new Yazici().Yaz(g);   // "Gönderi yazıldı"!
```

Nesne aslında bir `Koli`, ama değişkenin tanımlı tipi `Gonderi`. Derleyici derlerken sadece bunu biliyor; bu yüzden `Yaz(Gonderi)`'yi seçiyor. Nesnenin gerçek tipine bakmıyor.

Overriding'de ise tersi oluyor: `g.UcretHesapla()` çağrısında nesnenin gerçek tipine bakılıyor ve `Koli`'nin metodu çalışıyor.

Kısaca: **Overloading'de karar değişkene bakarak, overriding'de nesneye bakarak verilir.**

##### 💡 Mülakat notu: Overloading ile overriding farkı

**Overloading:** Aynı isimde, farklı parametreli metotlar yazmak (`Hesapla(decimal)`, `Hesapla(decimal, string)`). Hangisinin çağrılacağına derleyici, derleme zamanında, argümanların **tanımlı** tiplerine bakarak karar verir (compile-time polymorphism). Sadece dönüş tipi farklıysa overload olmaz, derleme hatasıdır.

**Overriding:** Alt sınıfın, üst sınıftaki `virtual` ya da `abstract` metodu aynı imzayla `override` ile yeniden yazması. Hangisinin çalışacağına çalışma zamanında nesnenin **gerçek** tipine bakılarak karar verilir (runtime polymorphism).

```csharp
Gonderi g = new Koli();
g.UcretHesapla();      // override: Koli'nin metodu çalışır (gerçek tip)
yazici.Yaz(g);         // overload: Yaz(Gonderi) seçilir (tanımlı tip)
```

### Ek: abstract metot, virtual metot ve zengin/anemik model

#### 1. Bu DDD gibi bir şey mi?

Evet. Bu yaklaşım DDD'nin (Domain-Driven Design) temel taşlarından biri, ama DDD'nin tamamı değil.

DDD'de bu fikrin adı **zengin domain modeli** (rich domain model): İş kuralları, verinin bulunduğu nesnenin içinde durur. `Hesap` kendi bakiyesini korur, `Kargo` kendi durum geçişlerini korur.

Tersi **anemik domain modeli** (anemic domain model): Nesneler sadece veri taşır (hepsi `public get; set;`), kurallar ise dışarıdaki servislerde durur:

```csharp
// Anemik: Hesap sadece veri torbası
public class Hesap
{
    public decimal Bakiye { get; set; }
}

// Kural dışarıda, serviste
public class HesapServisi
{
    public void ParaCek(Hesap hesap, decimal tutar)
    {
        if (tutar > hesap.Bakiye) throw new InvalidOperationException("Yetersiz bakiye");
        hesap.Bakiye -= tutar;
    }
}
```

Bu çalışır, ama başka bir servis `hesap.Bakiye -= 500` yazarak kuralı atlayabilir. Zengin modelde kural nesnenin içinde olduğu için atlanamaz.

DDD bundan çok daha geniş bir yaklaşım. Ortak dil (ubiquitous language), bounded context, aggregate, value object, domain event gibi kavramları var. Encapsulation bunların temeli: DDD'deki **aggregate**, tam olarak "kendi kurallarını koruyan, dışarıdan sadece metotlarla değiştirilebilen nesne grubu" demek. Bunları **9. Uygulama mimarisi** konusunda detaylı göreceğiz.

Mülakat için: "Encapsulation'ı domain modelinde kullanıyorum; iş kurallarını entity'nin içine koyup anemik modelden kaçınıyorum" demek iyi bir cümle.

#### 2. abstract method ile virtual method farkı

İkisi de alt sınıfın metodu `override` etmesine izin verir. Fark şu: **abstract'ın gövdesi yoktur ve override zorunludur; virtual'ın gövdesi (varsayılan davranışı) vardır ve override isteğe bağlıdır.**

```csharp
public abstract class Gonderi
{
    // abstract: gövde YOK, "nasıl hesaplanacağını ben bilmiyorum, her alt sınıf kendisi söylesin"
    public abstract decimal TemelUcret();

    // virtual: gövde VAR, "varsayılan sigorta 10 TL, isteyen değiştirsin"
    public virtual decimal Sigorta() => 10m;

    public decimal ToplamUcret() => TemelUcret() + Sigorta();
}
```

Alt sınıflar:

```csharp
public class Koli : Gonderi
{
    public decimal AgirlikKg { get; init; }

    public override decimal TemelUcret() => AgirlikKg * 12.5m;   // ZORUNLU: yazmasaydı derleme hatası
    // Sigorta() yazmadı → varsayılan 10 kullanılır
}

public class Evrak : Gonderi
{
    public override decimal TemelUcret() => 30m;   // zorunlu
    public override decimal Sigorta() => 0m;       // isteğe bağlı: evrakta sigorta yok, değiştirdi
}

public class DegerliKoli : Koli
{
    public override decimal Sigorta() => base.Sigorta() + 50m;   // üstteki varsayılanı kullanıp üstüne ekledi
}

new Koli { AgirlikKg = 4 }.ToplamUcret();          // 50 + 10 = 60
new Evrak().ToplamUcret();                          // 30 + 0  = 30
new DegerliKoli { AgirlikKg = 4 }.ToplamUcret();   // 50 + 60 = 110
```

`base.Sigorta()`, üst sınıftaki varsayılan davranışı çağırmayı sağlar. Bu sadece **virtual**'da anlamlıdır; abstract metodun çağrılacak bir gövdesi yoktur.

| | abstract metot | virtual metot |
| --- | --- | --- |
| Gövdesi var mı? | Hayır | Evet (varsayılan davranış) |
| Alt sınıf override etmek zorunda mı? | **Evet** | Hayır, isteğe bağlı |
| Nerede tanımlanabilir? | Sadece abstract class'ta | Her class'ta |
| `base.Metot()` çağrılabilir mi? | Hayır, çağrılacak gövde yok | Evet |
| Ne zaman? | Her alt sınıfın mutlaka kendi yazması gerekiyorsa | Makul bir varsayılan var, gerekirse değiştirilsin |

Kural: **"Varsayılan bir davranış var mı?"** Yoksa abstract, varsa virtual.

##### Bonus: override yerine `new` yazarsan ne olur?

Mülakatta bazen bununla birlikte sorulur. Üst sınıftaki metodu `override` yerine `new` ile yazarsan buna **method hiding** denir:

```csharp
public class Gonderi
{
    public virtual string Tur() => "Gönderi";
}

public class Koli : Gonderi
{
    public new string Tur() => "Koli";   // override DEĞİL, gizleme
}

Gonderi g = new Koli();
Console.WriteLine(g.Tur());   // "Gönderi"!
```

`new` ile yazılan metot üsttekinin yerine geçmez; ikisi yan yana yaşar. Hangisinin çağrılacağına, overloading'deki gibi **değişkenin tanımlı tipine** bakılır. Değişken `Gonderi` olduğu için `Gonderi`'nin metodu çalıştı. `override` olsaydı "Koli" yazardı. Pratikte `new` ile metot gizlemek neredeyse hiç istenmez ve kafa karıştırır; polymorphism istiyorsan `override` kullan.

##### 💡 Mülakat notu: abstract metot ile virtual metot farkı

**abstract metot:** Gövdesi yoktur, sadece abstract class'ta tanımlanabilir ve alt sınıf onu **override etmek zorundadır**. Her alt sınıfın kendi uygulamasını yazması gerektiğinde kullanılır.

**virtual metot:** Gövdesi (varsayılan davranışı) vardır; alt sınıf **isterse** override eder, etmezse varsayılan kullanılır. Override eden alt sınıf `base.Metot()` ile varsayılanı çağırıp üzerine ekleyebilir.

Kural: varsayılan bir davranış yoksa abstract, varsa virtual.

**override ile new farkı:** `override` üst sınıfın metodunun yerine geçer; çağrıda nesnenin gerçek tipine bakılır (polymorphism). `new` metodu gizler (method hiding); iki metot yan yana yaşar ve değişkenin tanımlı tipine göre seçilir. `Gonderi g = new Koli();` için `override` ise Koli'nin, `new` ise Gönderi'nin metodu çalışır.

##### 💡 Mülakat notu: Zengin ve anemik domain modeli

**Zengin domain modeli:** İş kuralları verinin bulunduğu nesnenin içinde durur (`Hesap.ParaCek` bakiye kontrolünü kendisi yapar); veri dışarıdan sadece metotlarla değiştirilebilir. Encapsulation'ın domain'e uygulanmasıdır ve DDD'nin temelidir (aggregate'ler kendi kurallarını korur).

**Anemik domain modeli:** Nesneler sadece veri taşır (`public get; set;`), kurallar dışarıdaki servislerdedir. Başka bir kod kuralı atlayıp veriyi doğrudan değiştirebilir; DDD'de anti-pattern sayılır.

### Ek: Dependency injection arka planda nasıl çalışır?

Bu kısım OOP'yi DI'a bağlıyor. Framework'ün arka planda gerçekte ne yaptığına bakalım.

#### Adım 1: Kodda ne var?

```csharp
// Sözleşme: "mail gönderebilen bir şey"
public interface IMailService
{
    Task GonderAsync(string alici, string konu, string icerik);
}

// Gerçek iş yapan sınıf
public class SmtpMailService : IMailService
{
    public async Task GonderAsync(string alici, string konu, string icerik)
    {
        // SMTP sunucusuna bağlan, maili gönder...
    }
}

// Kullanan yer: sadece interface'i biliyor
public class KargoServisi
{
    private readonly IMailService _mail;

    public KargoServisi(IMailService mail)   // "bana bir IMailService ver"
    {
        _mail = mail;
    }

    public async Task TeslimEt(Kargo kargo)
    {
        kargo.TeslimEt();
        await _mail.GonderAsync(kargo.AliciEmail, "Teslim edildi", "Kargonuz teslim edildi.");
    }
}
```

`KargoServisi` hiçbir yerde `SmtpMailService` adını geçirmiyor. Peki o çalıştığında gerçekten mail nasıl gidiyor?

#### Adım 2: Kayıt, yani "eşleştirme tablosu"

`Program.cs`'te şunu yazıyorsun:

```csharp
builder.Services.AddScoped<IMailService, SmtpMailService>();
builder.Services.AddScoped<KargoServisi>();
```

Bu satır hiçbir nesne oluşturmuyor. Sadece DI konteynerine bir **kural** veriyor: "Biri senden `IMailService` isterse, ona bir `SmtpMailService` oluşturup ver."

DI konteynerini içeride kabaca bir sözlük gibi düşünebilirsin:

```csharp
// Konteynerin içinde tutulan eşleştirme (basitleştirilmiş)
var kayitlar = new Dictionary<Type, Type>
{
    [typeof(IMailService)] = typeof(SmtpMailService),
    [typeof(KargoServisi)] = typeof(KargoServisi),
};
```

#### Adım 3: Biri KargoServisi istediğinde ne oluyor?

Bir HTTP isteği geldi ve controller'ın `KargoServisi`'ne ihtiyacı var. Konteyner şunları yapıyor:

1. "`KargoServisi` istendi. Tablodaki karşılığı: `KargoServisi`. Bunu oluşturayım."
2. `KargoServisi`'nin constructor'ına bakıyor: "Bu constructor bir `IMailService` istiyor."
3. Tabloya bakıyor: "`IMailService` → `SmtpMailService`."
4. Önce bir `SmtpMailService` oluşturuyor.
5. Sonra onu constructor'a vererek `KargoServisi`'ni oluşturuyor.

Yani konteyner senin yerine kabaca şu kodu yazıp çalıştırıyor:

```csharp
IMailService mail = new SmtpMailService();          // tablodan buldu, oluşturdu
var kargoServisi = new KargoServisi(mail);          // constructor'a verdi
```

`SmtpMailService`'in de constructor'ında bir şey isteseydi (örneğin `ILogger`), konteyner aynı işlemi onun için de yapardı. Bütün bağımlılık zincirini bu şekilde baştan sona kendisi kuruyor.

#### Adım 4: Interface tipindeki değişken nasıl iş yapıyor?

Buradaki kilit nokta, en başta konuştuğumuz konulardan geliyor:

```csharp
IMailService mail = new SmtpMailService();
```

- Değişkenin **tanımlı tipi**: `IMailService`
- Değişkenin içinde duran şey: heap'teki bir **`SmtpMailService` nesnesinin adresi**

Interface'in kendisi hiçbir zaman iş yapmıyor; zaten yapamaz, gövdesi yok. `_mail` değişkeni **gerçek bir `SmtpMailService` nesnesini** gösteriyor; sadece etiketi `IMailService`.

`_mail.GonderAsync(...)` çağrıldığında, override'da gördüğümüz gibi, çalışma zamanında **nesnenin gerçek tipine** bakılıyor. Nesne bir `SmtpMailService` olduğu için onun `GonderAsync` metodu çalışıyor. Bu bir runtime polymorphism örneği.

Koli benzetmesiyle: Kolinin üstünde "mail gönderici" yazıyor (interface). `KargoServisi` sadece etikete bakıyor ve "mail gönder" diyor. Kolinin içinde ise gerçek bir SMTP mailcisi oturuyor ve işi o yapıyor.

#### Neden bu kadar dolambaçlı?

Çünkü `KargoServisi`'ne dokunmadan içerideki işçiyi değiştirebiliyorsun:

```csharp
// Canlıda SMTP yerine SendGrid kullanmaya karar verdin
builder.Services.AddScoped<IMailService, SendGridMailService>();   // sadece bu satır değişti

// Geliştirme ortamında gerçek mail gitmesin, konsola yazsın
builder.Services.AddScoped<IMailService, KonsolMailService>();
```

Testte de konteynere gerek kalmadan sahte bir uygulama verebilirsin:

```csharp
public class SahteMailService : IMailService
{
    public List<string> Gonderilenler { get; } = new();
    public Task GonderAsync(string alici, string konu, string icerik)
    {
        Gonderilenler.Add(alici);   // gerçekten göndermiyor, sadece kaydediyor
        return Task.CompletedTask;
    }
}

var sahte = new SahteMailService();
var servis = new KargoServisi(sahte);
await servis.TeslimEt(kargo);
Assert.Contains(kargo.AliciEmail, sahte.Gonderilenler);   // mail gönderilmeye çalışıldı mı?
```

`KargoServisi` içinde `new SmtpMailService()` yazsaydı bunların hiçbirini yapamazdın: her testte gerçek mail giderdi ve sağlayıcıyı değiştirmek için `KargoServisi`'ni açıp değiştirmen gerekirdi.

Bu, SOLID'in **D**'si (Dependency Inversion): "Somut sınıfa değil, soyutlamaya bağlı ol." DI konteyneri de bu prensibi uygulamayı kolaylaştıran araç. İkisini 7. parçada ayrıca konuşacağız; yaşam süreleri (`AddScoped`, `AddSingleton`, `AddTransient`) ise **3. ASP.NET Core** konusunda.

##### 💡 Mülakat notu: Dependency injection nasıl çalışır?

1. **Kayıt:** `builder.Services.AddScoped<IMailService, SmtpMailService>();` hiçbir nesne oluşturmaz; konteynere "IMailService istenirse SmtpMailService ver" eşleştirmesini kaydeder.
2. **Çözümleme:** Bir sınıf (ör. `KargoServisi`) istendiğinde konteyner onun constructor'ına bakar, ihtiyaç duyduğu her bağımlılığı eşleştirme tablosundan bulup oluşturur (zincirleme olarak) ve constructor'a verir. Yani `new KargoServisi(new SmtpMailService())` kodunu senin yerine yazar.
3. **Çağrı:** `IMailService _mail` değişkeninin tanımlı tipi interface'tir ama içinde bir `SmtpMailService` nesnesinin adresi vardır. `_mail.GonderAsync()` çağrıldığında çalışma zamanında nesnenin gerçek tipine bakılır ve `SmtpMailService`'in metodu çalışır (runtime polymorphism). Interface'in kendisi iş yapmaz.

Faydası: `KargoServisi` somut sınıfı tanımadığı için uygulama sadece kayıt satırını değiştirerek değiştirilebilir (SMTP → SendGrid, geliştirmede konsol) ve testte sahte bir uygulama verilebilir. Bu, Dependency Inversion prensibinin uygulanmasıdır.

### 🧪 Alıştırma

Bir arkadaşın şöyle bir sınıf yazmış:

```csharp
public class Hesap
{
    public decimal Bakiye;
}

// başka bir yerde:
hesap.Bakiye -= 500;
```

1. Bu kodda hangi OOP prensibi ihlal ediliyor?
2. Bakiyenin eksiye düşmemesi gerekiyorsa, bu sınıfı nasıl düzeltirsin?

<details>
<summary>Cevap</summary>

1 doğru: **encapsulation** ihlal ediliyor. `Bakiye` public bir alan; kod herhangi bir yerden onu istediği gibi değiştirebiliyor ve "bakiye eksiye düşmesin" kuralını koruyan hiç kimse yok.

2'yi az önceki `Kargo` örneğiyle aynı mantıkla çözüyoruz. Üç adım:

1. **Veriyi dışarıya kapat:** `Bakiye` dışarıdan okunabilsin ama değiştirilemesin.
2. **Değişikliği bir metoda al:** Para çekmek için bir metot olsun.
3. **Kuralı o metodun içine koy:** Bakiye yetmiyorsa izin verme.

```csharp
public class Hesap
{
    public decimal Bakiye { get; private set; }   // 1. dışarıdan okunur, değiştirilemez

    public void ParaCek(decimal tutar)            // 2. değişiklik sadece buradan
    {
        if (tutar <= 0)
            throw new ArgumentException("Tutar pozitif olmalı");

        if (tutar > Bakiye)                       // 3. kural burada korunuyor
            throw new InvalidOperationException("Yetersiz bakiye");

        Bakiye -= tutar;
    }

    public void ParaYatir(decimal tutar)
    {
        if (tutar <= 0)
            throw new ArgumentException("Tutar pozitif olmalı");

        Bakiye += tutar;
    }
}
```

Artık:

```csharp
hesap.Bakiye -= 500;   // DERLEME HATASI: set private
hesap.ParaCek(500);    // bakiye yetmiyorsa exception, hesap eksiye düşmüyor
```

Farkı şöyle düşün: İlk versiyonda bakiyeyi değiştiren 20 farklı yer varsa, kuralı 20 yerde ayrı ayrı yazman gerekirdi ve biri mutlaka unuturdu. Şimdi kural **tek bir yerde**, `Hesap`'ın içinde. Hesap nesnesi kendini koruyor; dışarıdan onu geçersiz bir duruma sokmanın yolu yok.

İki ek not:

- Exception yerine az önce konuştuğumuz **Result pattern** de kullanılabilir. "Yetersiz bakiye" beklenen bir iş kuralı hatası olduğu için `Result` döndürmek de mantıklı bir seçim.
- Bu sınıfı **aynı anda birden fazla thread** kullanırsa `ParaCek`'teki "kontrol et, sonra çıkar" kısmı thread konusundaki check-then-act sorununa döner; o zaman `lock` gerekir. Encapsulation'ın bir faydası da bu: kilidi koyman gereken tek bir yer var, o da `ParaCek` metodu.

</details>

## 2. parça: Composition over inheritance (kalıtım yerine birleştirme)

Yaygın bir tasarım tavsiyesi: **"Davranışı paylaşmak için önce kalıtımı değil, birleştirmeyi düşün."** Kalıtım kötü değil; ama sanıldığından çok daha az yerde doğru araç.

### İki ilişki türü

- **Inheritance (kalıtım), "is-a" (bir türüdür):** `Koli : Gonderi`, yani koli bir gönderidir.
- **Composition (birleştirme), "has-a" (sahiptir):** Kargonun bir fiyat hesaplayıcısı **vardır**, bir sigortası **vardır**. Davranış, nesnenin içine konan başka nesnelerden gelir.

### Sorun: kalıtımla özellik eklemek

Kargo türlerin var: koli ve evrak. Sonra bazı kargolar **hızlı** gönderim, bazıları **sigortalı** olmaya başlıyor. Bunu kalıtımla çözmeye çalışırsan:

```csharp
public class Gonderi { }

public class Koli : Gonderi { }
public class Evrak : Gonderi { }

public class HizliKoli : Koli { }
public class SigortaliKoli : Koli { }
public class HizliSigortaliKoli : Koli { }   // hızlı mı'dan mı türesin, sigortalı mı'dan mı?

public class HizliEvrak : Evrak { }
public class SigortaliEvrak : Evrak { }
public class HizliSigortaliEvrak : Evrak { }
```

Yarın bir de "soğuk zincir" özelliği gelirse sınıf sayısı tekrar ikiye katlanır. Her yeni özellik **sınıf patlamasına** yol açıyor. Ayrıca `HizliSigortaliKoli` hem `HizliKoli`'den hem `SigortaliKoli`'den türeyemez, çünkü C#'ta tek kalıtım var; hızlı gönderim mantığını bir yerde kopyalamak zorunda kalırsın.

Kalıtımın iki sorunu daha var:

- **Sıkı bağ (kırılgan temel sınıf):** Alt sınıf, üst sınıfın iç detaylarına bağımlıdır. `Gonderi`'de bir metodun davranışını değiştirdiğinde, ondan türeyen bütün sınıflar etkilenir; bazıları beklenmedik şekilde bozulur.
- **Derleme zamanında sabit:** Bir nesnenin sınıfı oluşturulduktan sonra değişmez. Bir koli sonradan sigortalı olursa, onu `SigortaliKoli`'ye çeviremezsin.

### Çözüm: composition

Özellikleri ayrı nesneler olarak tasarlayıp kargonun **içine koyarsın**:

```csharp
public interface ITeslimatYontemi
{
    decimal EkUcret();
    int TahminiGun();
}

public class StandartTeslimat : ITeslimatYontemi
{
    public decimal EkUcret() => 0m;
    public int TahminiGun() => 3;
}

public class HizliTeslimat : ITeslimatYontemi
{
    public decimal EkUcret() => 50m;
    public int TahminiGun() => 1;
}

public interface ISigorta
{
    decimal Ucret(decimal deger);
}

public class SigortaYok : ISigorta
{
    public decimal Ucret(decimal deger) => 0m;
}

public class StandartSigorta : ISigorta
{
    public decimal Ucret(decimal deger) => deger * 0.01m;
}
```

Kargo bunlara **sahip olur**:

```csharp
public class Kargo
{
    public decimal AgirlikKg { get; init; }
    public decimal Deger { get; init; }
    public ITeslimatYontemi Teslimat { get; set; }   // has-a
    public ISigorta Sigorta { get; set; }            // has-a

    public Kargo(ITeslimatYontemi teslimat, ISigorta sigorta)
    {
        Teslimat = teslimat;
        Sigorta = sigorta;
    }

    public decimal ToplamUcret()
        => AgirlikKg * 12.5m + Teslimat.EkUcret() + Sigorta.Ucret(Deger);
}
```

Artık her kombinasyon, yeni sınıf yazmadan kurulabiliyor:

```csharp
var normal          = new Kargo(new StandartTeslimat(), new SigortaYok())      { AgirlikKg = 4 };
var hizliSigortali  = new Kargo(new HizliTeslimat(),    new StandartSigorta()) { AgirlikKg = 4, Deger = 5000 };

// Sonradan sigorta eklemek: çalışma zamanında parça değiştirmek
normal.Sigorta = new StandartSigorta();
```

"Soğuk zincir" özelliği gelirse yeni bir `ISogukZincir` bileşeni yazarsın; mevcut sınıfların hiçbirine dokunmazsın, sınıf sayısı katlanmaz.

Benzetme: Kalıtım, her seçenek kombinasyonu için ayrı bir araba modeli üretmek gibi (sunroof'lu, otomatik vitesli, sunroof'lu otomatik...). Composition ise tek bir araba gövdesine parçaları takmak: motoru, vites kutusunu, tavanı ayrı ayrı seçiyorsun.

### Kalıtım ne zaman doğru?

Composition her zaman kazanmıyor. Kalıtım şu durumlarda uygundur:

- Gerçek ve **kalıcı** bir "bir türüdür" ilişkisi var (`Koli` gerçekten bir `Gonderi`; bu sonradan değişmeyecek).
- Alt sınıflar üst sınıfın **bütün** davranışını mantıklı şekilde devralıyor (bir sonraki parçadaki Liskov prensibi).
- Hiyerarşi sığ ve sabit (bir ya da iki seviye).

Pratik bir kural: **"Bir türüdür" diyebiliyorsan ve bu sonradan değişmeyecekse kalıtım; "sahiptir" ya da "şunu yapabilir" diyorsan composition.** Hızlı olmak bir kargonun türü değil, sahip olduğu bir özellik; bu yüzden composition.

Backend'de bunu sürekli görüyorsun: `KargoServisi`'nin bir `IMailService`'i, bir `IKargoRepository`'si **var**. Servisler kalıtımla değil, constructor'dan aldıkları bileşenlerle davranış kazanıyor. Az önce konuştuğumuz DI, composition'ı kolaylaştıran araç.

### 💡 Mülakat notu: Composition over inheritance

**Kalıtım** "is-a" (bir türüdür), **composition** "has-a" (sahiptir) ilişkisidir. Composition'da davranış, nesnenin içine konan başka nesnelerden (genelde interface üzerinden) gelir.

Kalıtımla özellik eklemenin sorunları:
- **Sınıf patlaması:** Her özellik kombinasyonu ayrı sınıf ister (`HizliKoli`, `SigortaliKoli`, `HizliSigortaliKoli`...); C#'ta tek kalıtım olduğu için kod kopyalanır.
- **Sıkı bağ / kırılgan temel sınıf:** Üst sınıftaki değişiklik bütün alt sınıfları etkiler.
- **Derleme zamanında sabit:** Nesnenin davranışı çalışırken değiştirilemez.

Composition ile özellikler ayrı bileşenler (`ITeslimatYontemi`, `ISigorta`) olarak yazılır ve nesneye verilir; kombinasyonlar yeni sınıf yazmadan kurulur, bileşenler çalışma zamanında değiştirilebilir, yeni özellik mevcut kodu değiştirmeden eklenir.

Kalıtım gerçek ve kalıcı bir "bir türüdür" ilişkisinde, alt sınıf üst sınıfın bütün davranışını mantıklı şekilde devralıyorsa ve hiyerarşi sığsa uygundur. Backend'de servisler davranışı kalıtımla değil, DI ile aldıkları bileşenlerle kazanır.

### Ek: Araba ve motor örneğiyle composition

Günlük hayattan sade bir örnek: **araba ve motor.**

Sorunun cevabı: **Field olarak eklemek composition.** Interface şart değil. Interface, composition'ın üstüne eklenen bir esneklik; ona aşağıda geleceğim.

##### Önce kalıtım: "bir türüdür"

```csharp
public class Arac
{
    public void Calistir() => Console.WriteLine("Araç çalıştı");
}

public class Araba : Arac { }   // Araba BİR araçtır
```

Araba, aracın bütün özelliklerini **devralıyor**. Arabanın kendisi bir araç.

##### Composition: "sahiptir"

Bir araba **motor değildir**, ama bir motoru **vardır**. O yüzden motoru kalıtımla değil, arabanın içine bir alan olarak koyarız:

```csharp
public class Motor
{
    public void Calistir() => Console.WriteLine("Motor çalıştı");
}

public class Araba
{
    private readonly Motor _motor = new Motor();   // arabanın bir motoru VAR

    public void Calistir()
    {
        _motor.Calistir();                          // işi motora devrediyor
        Console.WriteLine("Araba yola çıkmaya hazır");
    }
}
```

İşte composition bu kadar: **`Araba`'nın içinde bir `Motor` alanı var ve araba işin bir kısmını ona yaptırıyor.** Interface yok, DI yok; yine de bu bir composition.

Composition'ın ne kazandırdığını görmek için kalıtımla yapmaya çalışalım:

```csharp
public class Araba : Motor { }   // "Araba bir motordur" → saçma
```

Kod çalışır ama anlamı yanlış. Araba motorun bütün metotlarını kendi metodu gibi devralır, motorla sıkı sıkıya yapışır. Yarın arabaya bir de klima, bir de radyo eklemek istesen hepsinden türeyemezsin, çünkü C#'ta tek kalıtım var. Composition'da ise sadece alan eklersin:

```csharp
public class Araba
{
    private readonly Motor _motor = new Motor();
    private readonly Klima _klima = new Klima();
    private readonly Radyo _radyo = new Radyo();
}
```

##### Interface nerede devreye giriyor?

Yukarıdaki arabada motor **sabit**: `new Motor()` ile içeride oluşturuluyor. Benzinli motoru elektrikliyle değiştirmek istersen `Araba` sınıfını açıp değiştirmen gerekir.

Motoru değiştirilebilir yapmak için alanın tipini bir interface yapar ve motoru dışarıdan verirsin:

```csharp
public interface IMotor
{
    void Calistir();
}

public class BenzinliMotor : IMotor
{
    public void Calistir() => Console.WriteLine("Benzinli motor çalıştı: vrooom");
}

public class ElektrikliMotor : IMotor
{
    public void Calistir() => Console.WriteLine("Elektrikli motor çalıştı: sessiz");
}

public class Araba
{
    private readonly IMotor _motor;              // hâlâ composition: arabanın bir motoru var

    public Araba(IMotor motor) => _motor = motor;   // ama hangi motor olacağını dışarıdan veriyorsun

    public void Calistir() => _motor.Calistir();
}

var benzinli   = new Araba(new BenzinliMotor());
var elektrikli = new Araba(new ElektrikliMotor());   // Araba sınıfına hiç dokunmadık
```

Yani:

| | Ne var? | Sonuç |
| --- | --- | --- |
| `private Motor _motor = new Motor();` | Composition | Arabanın bir motoru var, ama motor türü **sabit** |
| `private IMotor _motor;` + constructor'dan almak | Composition + interface | Arabanın bir motoru var ve motor **değiştirilebilir** |

Composition'ı composition yapan **"içinde başka bir nesne tutmak"**. Interface ise o parçayı **takılıp çıkarılabilir** hale getiriyor. Az önceki mail örneğinde `KargoServisi`'nin içinde `IMailService` alanı tutması da tam olarak ikinci satır: composition + interface, üstüne motoru dışarıdan veren de DI konteyneri.

##### 💡 Mülakat notu: Composition nedir?

**Composition**, bir sınıfın içinde başka bir nesneyi alan olarak tutması ve işin bir kısmını ona devretmesidir ("has-a": arabanın bir motoru vardır). **Kalıtım** ise "is-a"dır (araba bir araçtır).

```csharp
public class Araba
{
    private readonly IMotor _motor;              // composition
    public Araba(IMotor motor) => _motor = motor;
    public void Calistir() => _motor.Calistir(); // işi bileşene devrediyor
}
```

Composition için interface şart değildir; `private Motor _motor = new Motor();` da composition'dır ama bileşen sabittir. Alanın tipi interface olup bileşen dışarıdan (constructor / DI) verilirse bileşen değiştirilebilir hale gelir: aynı `Araba` sınıfı benzinli ya da elektrikli motorla çalışır.

Kalıtım yerine composition tercih edilmesinin nedenleri: C#'ta tek kalıtım vardır ama istenildiği kadar bileşen eklenebilir; kalıtım alt sınıfı üst sınıfa sıkıca bağlar; composition'da bileşenler bağımsızdır ve değiştirilebilir.

### 🧪 Alıştırma

Bir şirkette her çalışan **not tutabilsin** diye şöyle bir tasarım yapılmış:

```csharp
public class NotTutan
{
    protected void NotAl(string not) => Console.WriteLine(not);
}

public class Muhasebeci : NotTutan { }
public class Sofor : NotTutan { }
```

"Muhasebeci bir not tutucudur" demek mantıklı mı? Bunu composition ile nasıl yazardın?

<details>
<summary>Cevap</summary>

Muhasebeci not tutmayı **kendisi olarak** değil, **sahip olduğu** bir şey üzerinden yapıyor. Tamamlanmış hali:

```csharp
public class NotDefteri
{
    public void NotAl(string not) => Console.WriteLine(not);
}

public class Muhasebeci
{
    private readonly NotDefteri _defter = new NotDefteri();   // muhasebecinin bir defteri VAR

    public void FaturaKes()
    {
        // ... fatura işlemleri ...
        _defter.NotAl("Fatura kesildi");   // not alma işini deftere devrediyor
    }
}
```

Bir adım daha ileri götürüp defteri değiştirilebilir yaparsan (bir önceki motor örneğindeki gibi):

```csharp
public interface INotDefteri
{
    void NotAl(string not);
}

public class KagitDefter : INotDefteri
{
    public void NotAl(string not) => Console.WriteLine($"Kağıda yazıldı: {not}");
}

public class TabletDefter : INotDefteri
{
    public void NotAl(string not) => Console.WriteLine($"Tablete kaydedildi: {not}");
}

public class Muhasebeci
{
    private readonly INotDefteri _defter;
    public Muhasebeci(INotDefteri defter) => _defter = defter;

    public void FaturaKes() => _defter.NotAl("Fatura kesildi");
}

var eskiUsul = new Muhasebeci(new KagitDefter());
var modern   = new Muhasebeci(new TabletDefter());
```

Bu tasarımın kalıtıma göre iki somut kazancı var:

1. **Kalıtım hakkı boşta kaldı.** İlk tasarımda `Muhasebeci` tek kalıtım hakkını `NotTutan` için harcamıştı. Asıl anlamlı ilişki ise "muhasebeci bir **çalışandır**". Composition ile `public class Muhasebeci : Calisan` yazabilirsin; not tutma yeteneğini de alan olarak taşırsın.
2. **Parça değiştirilebilir.** Kağıttan tablete geçmek için `Muhasebeci`'ye dokunmuyorsun.

Gerçek koddaki karşılığı tam olarak ASP.NET Core'daki loglama: Servisler `LoglayanServis`'ten türemiyor; constructor'dan bir `ILogger<KargoServisi>` alıp onu alan olarak tutuyor. Yani `_defter` yerine `_logger`.

```csharp
public class KargoServisi(ILogger<KargoServisi> logger)
{
    public void TeslimEt() => logger.LogInformation("Kargo teslim edildi");
}
```

</details>

## 3. parça: S, Single Responsibility Principle (tek sorumluluk)

**"Bir sınıfın değişmek için tek bir nedeni olmalı."**

Sık yapılan bir yanlış anlama, bunu "bir sınıf tek bir iş yapmalı" diye okumak. Asıl anlamı şu: Bir sınıfı değiştirmeni gerektirecek **tek bir sebep** (genelde tek bir talep sahibi, tek bir iş alanı) olmalı.

### Günlük hayattan

Küçük bir restoranda tek bir kişi hem yemek yapıyor, hem hesabı kesiyor, hem de muhasebe defterini tutuyor.

- Şef menüyü değiştirmek isterse o kişiyi eğitmen gerekiyor.
- Vergi kanunu değişirse yine o kişiyi eğitmen gerekiyor.
- Kasa sistemi değişirse yine o kişi.

Üç farklı taraf (şef, muhasebe, kasa) aynı kişiyi değiştirmeye çalışıyor. O kişi hastalanınca her şey duruyor; birinin isteği için yapılan değişiklik diğer işleri bozabiliyor. Doğrusu aşçı, kasiyer ve muhasebeci olarak ayırmak; her birinin değişmek için tek bir sebebi olur.

### Kodda

Bir e-ticaret sitesinde sipariş tamamlanınca yapılan işler:

```csharp
// KÖTÜ: her şeyi yapan sınıf
public class SiparisIslemcisi
{
    public void Tamamla(Siparis siparis)
    {
        // 1. Fiyat hesaplama (iş kuralı)
        decimal toplam = siparis.Urunler.Sum(u => u.Fiyat * u.Adet);
        if (toplam > 1000) toplam *= 0.9m;   // %10 indirim
        siparis.Toplam = toplam;

        // 2. Veritabanına kaydetme
        using var baglanti = new SqlConnection("Server=...;Database=Shop");
        baglanti.Open();
        var komut = new SqlCommand("INSERT INTO Siparisler ...", baglanti);
        komut.ExecuteNonQuery();

        // 3. E-posta gönderme
        var smtp = new SmtpClient("smtp.firma.com");
        smtp.Send("noreply@firma.com", siparis.MusteriEmail, "Siparişiniz alındı", $"Toplam: {toplam}");

        // 4. Fatura PDF'i oluşturma
        var pdf = new PdfDocument();
        pdf.AddPage($"Fatura - {siparis.Id} - {toplam} TL");
        pdf.Save($"faturalar/{siparis.Id}.pdf");
    }
}
```

Bu sınıfın değişmek için **dört farklı sebebi** var:

1. Pazarlama indirim kuralını değiştirirse
2. Veritabanı SQL Server'dan PostgreSQL'e geçerse
3. E-posta sağlayıcısı değişirse ya da mail şablonu yenilenirse
4. Muhasebe fatura formatını değiştirirse

Her değişiklikte aynı sınıfı açıyorsun ve diğer üç işi bozma riskiyle karşı karşıyasın. Test etmek de neredeyse imkansız: İndirim kuralını test etmek isteyen her test gerçek veritabanına kayıt yapıyor, gerçek mail atıyor, diske PDF yazıyor.

Sorumlulukları ayırınca:

```csharp
// Her biri tek bir sebeple değişir
public class FiyatHesaplayici                       // pazarlama değiştirir
{
    public decimal Hesapla(Siparis s)
    {
        decimal toplam = s.Urunler.Sum(u => u.Fiyat * u.Adet);
        return toplam > 1000 ? toplam * 0.9m : toplam;
    }
}

public interface ISiparisRepository { void Kaydet(Siparis s); }          // veritabanı değişince
public interface IEpostaGonderici   { void Gonder(string alici, string konu, string icerik); }  // mail sağlayıcısı
public interface IFaturaOlusturucu  { void Olustur(Siparis s); }         // muhasebe

// Akışı yöneten sınıf: sadece "sipariş tamamlanınca hangi adımlar, hangi sırayla?" sorusuyla değişir
public class SiparisServisi(
    FiyatHesaplayici fiyat,
    ISiparisRepository repo,
    IEpostaGonderici eposta,
    IFaturaOlusturucu fatura)
{
    public void Tamamla(Siparis siparis)
    {
        siparis.Toplam = fiyat.Hesapla(siparis);
        repo.Kaydet(siparis);
        eposta.Gonder(siparis.MusteriEmail, "Siparişiniz alındı", $"Toplam: {siparis.Toplam}");
        fatura.Olustur(siparis);
    }
}
```

Artık:

- İndirim kuralı değişirse sadece `FiyatHesaplayici` değişir; mail ve veritabanı kodu güvende.
- İndirim kuralını test etmek için tek satırlık bir test yeterli: `new FiyatHesaplayici().Hesapla(siparis)`. Veritabanı yok, mail yok.
- `SiparisServisi` hâlâ dört işi **tetikliyor**, ama hiçbirini **kendisi yapmıyor**. Onun tek sorumluluğu akışı yönetmek.

Az önceki composition konusuyla bağlantısını görüyor musun? `SiparisServisi`, işleri kalıtımla değil, sahip olduğu bileşenlere devrederek yapıyor.

### Abartmamak da gerekir

SRP "her metodu ayrı sınıfa koy" demek değil. Birbirine sıkı bağlı ve hep birlikte değişen şeyleri ayırmak, onlarca küçük sınıf arasında kaybolmana yol açar. Kendine şu soruyu sor: **"Bu sınıfı değiştirmemi isteyecek kişiler/sebepler kimler?"** Birden fazla farklı taraf varsa ayırmayı düşün. Tek bir taraf varsa büyük bir sınıf bile SRP'ye uyuyor olabilir.

Bir de pratik işaret: Sınıfın adını tek bir şeyle açıklayamıyorsan (`SiparisVeFaturaVeMailYoneticisi`) ya da adında `Manager`, `Helper`, `Utils` gibi her şeyi kapsayan kelimeler varsa, büyük ihtimalle birden fazla sorumluluğu var.

### 💡 Mülakat notu: Single Responsibility Principle

"Bir sınıfın değişmek için tek bir nedeni olmalı." "Tek iş yapmalı" diye değil, "tek bir sebeple / tek bir talep sahibi için değişmeli" diye anlaşılmalıdır.

Örnek: Siparişin fiyatını hesaplayan, veritabanına kaydeden, e-posta gönderen ve fatura PDF'i oluşturan tek bir sınıfın dört değişme sebebi vardır (indirim kuralı, veritabanı, mail sağlayıcısı, fatura formatı). Biri değişirken diğerleri bozulabilir ve iş kuralı tek başına test edilemez. Çözüm: `FiyatHesaplayici`, `ISiparisRepository`, `IEpostaGonderici`, `IFaturaOlusturucu` olarak ayırmak; akışı yöneten `SiparisServisi` işleri bu bileşenlere devreder.

Faydaları: değişiklik yerel kalır, test kolaylaşır, kod okunur. Abartılmamalı: hep birlikte değişen şeyleri ayırmak gereksiz parçalanmaya yol açar. İşaretler: sınıf adı tek şeyle açıklanamıyorsa, `Manager` / `Helper` / `Utils` gibi isimler varsa, sınıf birden fazla sorumluluk taşıyor olabilir.

### 🧪 Alıştırma

```csharp
public class Kullanici
{
    public string Email { get; set; }
    public string Sifre { get; set; }

    public bool EmailGecerliMi() => Email.Contains("@");
    public void VeritabaninaKaydet() { /* SQL ile kaydeder */ }
    public string RaporOlustur() => $"Kullanıcı: {Email}";
}
```

1. Bu sınıfın değişmek için kaç farklı sebebi var? Hangileri?
2. Sence hangi metot sınıfta kalabilir, hangileri başka yere taşınmalı?

<details>
<summary>Cevap</summary>

Sınıfın **üç** farklı değişme sebebi var, yani üç farklı sorumluluğu var:

1. **Doğrulama kuralları:** "Geçerli e-posta nedir?" kuralı değişirse (`EmailGecerliMi`).
2. **Kayıt yöntemi:** Veritabanı, tablo yapısı ya da ORM değişirse (`VeritabaninaKaydet`).
3. **Rapor formatı:** Rapor PDF olsun, başka alanlar eklensin denirse (`RaporOlustur`).

Bu üç değişikliği genelde farklı kişiler ister: iş kuralını ürün ekibi, kaydı altyapı/veritabanı tarafı, raporu yönetim ya da muhasebe.

`EmailGecerliMi` sınıfta kalabilir. Kullanıcının kendi verisiyle ilgili bir kural ve encapsulation açısından verinin yanında durması mantıklı. Diğer ikisi taşınmalı:

```csharp
public class Kullanici
{
    public string Email { get; private set; }
    public string SifreHash { get; private set; }

    public bool EmailGecerliMi() => Email.Contains('@');   // kendi verisiyle ilgili kural: burada kalır
}

public class KullaniciRepository(AppDbContext db)            // kayıt sorumluluğu
{
    public Task KaydetAsync(Kullanici k) { db.Kullanicilar.Add(k); return db.SaveChangesAsync(); }
}

public class KullaniciRaporlayici                             // rapor sorumluluğu
{
    public string Olustur(Kullanici k) => $"Kullanıcı: {k.Email}";
}
```

Artık rapor formatı değişince `Kullanici` sınıfına dokunulmuyor; veritabanı değişince de rapor kodu etkilenmiyor. (Ek not: şifre düz metin olarak tutulmaz, hash'lenir.)

</details>

## 4. parça: O, Open/Closed Principle (açık/kapalı)

**"Yazılım genişlemeye açık, değişikliğe kapalı olmalı."**

Yani yeni bir özellik eklemek için **çalışan kodu açıp değiştirmek** yerine, **yeni kod ekleyerek** genişletebilmelisin.

### Günlük hayattan

Evindeki **duvar prizi**. Yeni bir cihaz aldığında (telefon şarjı, ütü, kahve makinesi) duvarı kırıp elektrik tesisatını yeniden döşemezsin. Cihazı prize takarsın, çalışır.

- Priz **değişikliğe kapalı**: tesisata dokunmuyorsun.
- Priz **genişlemeye açık**: istediğin kadar yeni cihaz takabiliyorsun.

Bunu mümkün kılan, prizin **standart bir arayüz** olması. Fişi bu standarda uyan her cihaz çalışır.

### Kodda

Bir e-ticaret sitesinde ödeme alınıyor:

```csharp
// KÖTÜ: her yeni ödeme yöntemi bu metodu değiştirmeyi gerektiriyor
public class OdemeServisi
{
    public void OdemeAl(Siparis siparis, string yontem)
    {
        if (yontem == "KrediKarti")
        {
            // banka API'sine bağlan, kartı çek...
        }
        else if (yontem == "Havale")
        {
            // IBAN bilgisi oluştur, ödemeyi beklemeye al...
        }
        else if (yontem == "KapidaOdeme")
        {
            // kapıda ödeme ücreti ekle...
        }
        else
        {
            throw new NotSupportedException(yontem);
        }
    }
}
```

Yarın "PayPal ile ödeme" gelirse ne olur? `OdemeServisi`'ni açıp yeni bir `else if` eklersin. Bunun sorunları:

- **Çalışan kodu değiştiriyorsun.** PayPal'ı eklerken yanlışlıkla kredi kartı kısmını bozabilirsin; kredi kartını da yeniden test etmen gerekir.
- **Metot sürekli büyüyor.** 10 ödeme yönteminde yüzlerce satırlık bir `if` zinciri.
- **Aynı `if` başka yerlere de yayılır.** İade işleminde, raporlamada... Yeni yöntem geldiğinde bütün bu yerleri bulup güncellemek zorundasın; birini unutursan hata.

Prize benzeyen çözüm: önce standardı (interface) tanımla, her ödeme yöntemi bu standarda uyan bir "cihaz" olsun.

```csharp
public interface IOdemeYontemi
{
    string Ad { get; }
    void OdemeAl(Siparis siparis);
}

public class KrediKartiOdeme : IOdemeYontemi
{
    public string Ad => "KrediKarti";
    public void OdemeAl(Siparis siparis) { /* banka API'si */ }
}

public class HavaleOdeme : IOdemeYontemi
{
    public string Ad => "Havale";
    public void OdemeAl(Siparis siparis) { /* IBAN bilgisi */ }
}

public class KapidaOdeme : IOdemeYontemi
{
    public string Ad => "KapidaOdeme";
    public void OdemeAl(Siparis siparis) { /* kapıda ödeme ücreti */ }
}
```

`OdemeServisi` artık yöntemleri tek tek bilmiyor:

```csharp
public class OdemeServisi(IEnumerable<IOdemeYontemi> yontemler)   // DI hepsini getirir
{
    public void OdemeAl(Siparis siparis, string yontemAdi)
    {
        var yontem = yontemler.FirstOrDefault(y => y.Ad == yontemAdi)
            ?? throw new NotSupportedException(yontemAdi);

        yontem.OdemeAl(siparis);   // polymorphism: hangi yöntemse onun metodu çalışır
    }
}
```

`Program.cs`'te kayıt:

```csharp
builder.Services.AddScoped<IOdemeYontemi, KrediKartiOdeme>();
builder.Services.AddScoped<IOdemeYontemi, HavaleOdeme>();
builder.Services.AddScoped<IOdemeYontemi, KapidaOdeme>();
```

(Aynı interface için birden fazla kayıt yapınca, `IEnumerable<IOdemeYontemi>` isteyen sınıfa DI hepsini birden verir.)

**PayPal geldiğinde ne yapıyorsun?**

```csharp
public class PayPalOdeme : IOdemeYontemi                       // 1. yeni sınıf
{
    public string Ad => "PayPal";
    public void OdemeAl(Siparis siparis) { /* PayPal API'si */ }
}

builder.Services.AddScoped<IOdemeYontemi, PayPalOdeme>();      // 2. tek satır kayıt
```

`OdemeServisi`'ne, `KrediKartiOdeme`'ye, `HavaleOdeme`'ye **hiç dokunmadın**. Çalışan kod değişmediği için onları bozma ihtimalin de yok. Yeni cihazı prize taktın.

### Neyin üzerine kurulu?

OCP aslında daha önce gördüğümüz iki şeyin birleşimi:

- **Abstraction:** Ortak bir standart (`IOdemeYontemi`).
- **Polymorphism:** `yontem.OdemeAl(siparis)` satırı her yöntem için farklı davranıyor.

Bu yapının bir adı da var: **Strategy pattern**. 11. parçada ayrıca göreceğiz.

### Her `if` OCP ihlali mi? Hayır.

`if (yas >= 18)` gibi basit, değişmesi beklenmeyen kontroller için interface yazmak gereksiz karmaşıklık yaratır. OCP'yi şu durumlarda düşün:

- Aynı tür `if` / `switch` zinciri **sürekli yeni bir dal** alıyorsa (yeni ödeme yöntemi, yeni kargo firması, yeni rapor formatı).
- Aynı `switch` **birden fazla yerde** tekrar ediyorsa.

Yani değişmesi **beklenen** noktalarda uygula.

### 💡 Mülakat notu: Open/Closed Principle

"Yazılım genişlemeye açık, değişikliğe kapalı olmalı": yeni özellik çalışan kodu değiştirerek değil, yeni kod ekleyerek gelmeli. Benzetme: duvar prizi; tesisata dokunmadan standarda uyan her cihaz takılabilir.

Örnek: `if (yontem == "KrediKarti") ... else if (yontem == "Havale") ...` şeklinde ödeme alan bir metot, her yeni yöntemde değiştirilmek zorundadır; çalışan kod bozulabilir ve aynı `if` zinciri başka yerlere yayılır. Çözüm: `IOdemeYontemi` interface'i ve her yöntem için ayrı sınıf. Servis `IEnumerable<IOdemeYontemi>` alır ve doğru yöntemi seçip çağırır. Yeni yöntem (PayPal) için yeni bir sınıf ve bir DI kaydı yeterlidir; mevcut sınıflara dokunulmaz.

OCP, abstraction ve polymorphism üzerine kuruludur; uygulama şekli Strategy pattern'dir. Her `if`'e uygulanmaz; sürekli yeni dal alan ya da birden fazla yerde tekrar eden `if` / `switch` zincirlerinde, yani değişmesi beklenen noktalarda kullanılır.

### Ek: Polymorphism adım adım: aynı satır nasıl farklı iş yapıyor?

Aynı satırın nasıl farklı şeyler yaptığını, somut bir çalıştırma üzerinden adım adım gösterelim.

Her sınıfın metodu ekrana kendi adını yazsın:

```csharp
public class KrediKartiOdeme : IOdemeYontemi
{
    public string Ad => "KrediKarti";
    public void OdemeAl(Siparis s) => Console.WriteLine("Kredi kartından çekildi");
}

public class HavaleOdeme : IOdemeYontemi
{
    public string Ad => "Havale";
    public void OdemeAl(Siparis s) => Console.WriteLine("Havale bilgisi gönderildi");
}
```

Servis:

```csharp
public void OdemeAl(Siparis siparis, string yontemAdi)
{
    IOdemeYontemi yontem = yontemler.First(y => y.Ad == yontemAdi);
    yontem.OdemeAl(siparis);   // ← bu satır
}
```

##### 1. çağrı: `OdemeAl(siparis, "KrediKarti")`

1. `First(...)` listeden adı "KrediKarti" olan nesneyi buluyor: bir **`KrediKartiOdeme` nesnesi**.
2. `yontem` değişkeninin tanımlı tipi `IOdemeYontemi`, ama içinde **`KrediKartiOdeme` nesnesinin adresi** var.
3. `yontem.OdemeAl(siparis)` çalışıyor. .NET şuna bakıyor: "`yontem`'in gösterdiği nesne gerçekte ne?" → `KrediKartiOdeme`. O sınıfın `OdemeAl`'ı çalışıyor.

Ekran: **Kredi kartından çekildi**

##### 2. çağrı: `OdemeAl(siparis, "Havale")`

1. `First(...)` bu sefer bir **`HavaleOdeme` nesnesi** buluyor.
2. `yontem`'in içinde artık **`HavaleOdeme` nesnesinin adresi** var.
3. **Aynı satır** çalışıyor: `yontem.OdemeAl(siparis)`. .NET yine soruyor: "Gösterilen nesne gerçekte ne?" → `HavaleOdeme`. Onun metodu çalışıyor.

Ekran: **Havale bilgisi gönderildi**

##### Yani

Kod satırı hiç değişmedi: `yontem.OdemeAl(siparis)`. Değişen şey, `yontem` değişkeninin **o anda gösterdiği nesne**. Hangi metodun çalışacağına satır yazılırken değil, **o satır çalıştığı anda, nesnenin gerçek tipine bakılarak** karar veriliyor. "Polymorphism" (çok biçimlilik) adı da buradan geliyor: tek bir satır, gösterdiği nesneye göre farklı biçimlerde davranıyor.

Bu daha önce gördüğümüz şeyin aynısı:

```csharp
IMailService mail = new SmtpMailService();
mail.GonderAsync(...);   // SmtpMailService'in metodu çalışır

Gonderi g = new Koli();
g.UcretHesapla();        // Koli'nin metodu çalışır
```

##### Polymorphism olmasaydı ne yazmak zorunda kalırdın?

Aynı satırın her yöntem için doğru metodu çağırması özelliği olmasaydı, hangi nesneyle uğraştığını kendin kontrol etmen gerekirdi:

```csharp
if (yontem is KrediKartiOdeme kk)
    kk.OdemeAl(siparis);
else if (yontem is HavaleOdeme h)
    h.OdemeAl(siparis);
else if (yontem is KapidaOdeme k)
    k.OdemeAl(siparis);
```

Bu da tam olarak kaçmaya çalıştığımız `if` zinciri. Her yeni yöntemde buraya bir satır eklemen gerekirdi. Polymorphism bu kontrolü senin yerine .NET'e yaptırıyor: **"Nesne ne ise onun metodunu çalıştır."** Bu sayede `OdemeServisi` yeni yöntemler eklendiğinde değişmek zorunda kalmıyor; OCP de buna dayanıyor.

Evet, bu **runtime (çalışma zamanı) polymorphism**.

- **Runtime polymorphism:** Aynı satır, değişkenin **gösterdiği nesnenin gerçek tipine** göre farklı metot çağırır. Karar program **çalışırken** verilir. `yontem.OdemeAl(siparis)` tam olarak bu: hangi nesne gelirse onun metodu çalışıyor. Interface'i uygulayarak ya da `virtual`/`abstract` + `override` ile olur.
- **Compile-time (derleme zamanı) polymorphism:** Overloading. Aynı isimde, farklı parametreli metotlar; hangisinin çağrılacağına derleyici, derleme sırasında **parametrelere bakarak** karar verir.

Ödeme örneğinin içinde ikisini yan yana görmek istersen:

```csharp
// Compile-time: aynı isim, farklı parametre. Derleyici, verdiğin parametreye bakıp seçer.
public void OdemeAl(Siparis siparis) { ... }
public void OdemeAl(Siparis siparis, string yontemAdi) { ... }

// Runtime: tek satır, gösterilen nesneye göre farklı metot.
yontem.OdemeAl(siparis);   // KrediKartiOdeme mi, HavaleOdeme mi? Çalışırken belli olur.
```

Mülakatta "polymorphism" dendiğinde genelde runtime olanı kastedilir; OCP ve Strategy pattern da onun üzerine kurulu.

### 🧪 Alıştırma



<details>
<summary>Cevap</summary>

Ortak bir interface yazılır, her bildirim türü onu uygular. İsimlendirmeye dikkat: interface'in adı **`IMailService` olmamalı**, çünkü SMS ya da WhatsApp mail değil. Ortak yeteneği anlatan bir isim seçmelisin: `IBildirimGonderici`. Bu küçük bir detay gibi görünse de interface'in adı, ona bağlanacak her şeyi kapsamalı; yoksa `WhatsAppGonderici : IMailService` gibi yanıltıcı bir kod ortaya çıkar.

```csharp
public interface IBildirimGonderici
{
    string Tur { get; }
    Task GonderAsync(string alici, string mesaj);
}

public class SmsGonderici : IBildirimGonderici
{
    public string Tur => "Sms";
    public Task GonderAsync(string alici, string mesaj) { /* SMS */ return Task.CompletedTask; }
}

public class EmailGonderici : IBildirimGonderici
{
    public string Tur => "Email";
    public Task GonderAsync(string alici, string mesaj) { /* e-posta */ return Task.CompletedTask; }
}

public class BildirimServisi(IEnumerable<IBildirimGonderici> gondericiler)
{
    public Task GonderAsync(string tur, string alici, string mesaj)
    {
        var gonderici = gondericiler.FirstOrDefault(g => g.Tur == tur)
            ?? throw new NotSupportedException(tur);
        return gonderici.GonderAsync(alici, mesaj);
    }
}
```

WhatsApp gelince:

```csharp
public class WhatsAppGonderici : IBildirimGonderici            // 1. yeni sınıf
{
    public string Tur => "WhatsApp";
    public Task GonderAsync(string alici, string mesaj) { /* WhatsApp API */ return Task.CompletedTask; }
}

builder.Services.AddScoped<IBildirimGonderici, WhatsAppGonderici>();   // 2. DI kaydı
```

`BildirimServisi`'ne, `SmsGonderici`'ye ve `EmailGonderici`'ye dokunmadın. OCP tam olarak bu.

</details>

## 5. parça: L, Liskov Substitution Principle (yerine geçebilme)

**"Bir alt sınıf, üst sınıfının kullanıldığı her yerde, programı bozmadan onun yerine kullanılabilmeli."**

Daha basit söylersek: Kod bir `Kus` bekliyorsa, ona hangi kuş türünü verirsen ver **beklendiği gibi** çalışmalı. Alt sınıf, üst sınıfın verdiği sözü bozmamalı.

### Günlük hayattan

Bir şirket, "**şoför** lazım" diye bir iş ilanı verdi. İlan şunu vaat ediyor: işe alınan kişi şirket aracını sürebilecek.

- Gelen kişi ehliyetli bir şoför: Sorun yok.
- Gelen kişi "kıdemli şoför": Daha tecrübeli ama yine araç sürüyor. Sorun yok, şoförün yerine geçebiliyor.
- Gelen kişi "şoför" unvanlı ama ehliyeti yok: Kâğıt üzerinde şoför, ama araca bindirdiğin anda iş çöküyor.

Üçüncüsü "şoför" ailesinden görünüyor ama şoförden beklenen sözü yerine getiremiyor. Liskov'un ihlali tam olarak bu: **Tip olarak uyuyor, davranış olarak uymuyor.**

### Klasik örnek: kuş ve penguen

```csharp
public class Kus
{
    public virtual void Uc() => Console.WriteLine("Kuş uçuyor");
}

public class Serce : Kus
{
    public override void Uc() => Console.WriteLine("Serçe uçuyor");
}

public class Penguen : Kus
{
    public override void Uc() => throw new NotSupportedException("Penguenler uçamaz!");
}
```

"Penguen bir kuştur" doğru bir cümle, kalıtım mantıklı görünüyor. Peki kuşlarla çalışan bir kod ne olur?

```csharp
void HepsiniUcur(List<Kus> kuslar)
{
    foreach (var kus in kuslar)
        kus.Uc();
}

HepsiniUcur(new List<Kus> { new Serce(), new Penguen() });
// Serçe uçuyor
// 💥 NotSupportedException: Penguenler uçamaz!
```

`HepsiniUcur` metodu yanlış bir şey yapmadı. `Kus` sınıfı "ben uçabilirim" diye söz verdi, metot da bu söze güvendi. Penguen ise o sözü bozdu. Penguen, `Kus`'un kullanıldığı yerde onun **yerine geçemiyor**: Liskov ihlali.

İhlalin bir sonraki adımı genelde şöyle bir kod oluyor:

```csharp
foreach (var kus in kuslar)
{
    if (kus is Penguen) continue;   // "penguense atla"
    kus.Uc();
}
```

Kuşlarla çalışan her yerde "penguen mi?" kontrolü yazmak zorunda kalırsın. Yarın devekuşu gelince bütün bu yerleri tekrar bulup güncellemen gerekir. Bu da az önceki OCP'yi bozar.

**Çözüm:** Hiyerarşiyi gerçeğe uygun kurmak. Her kuş uçmuyor; o zaman "uçmak" bütün kuşlara verilmemeli:

```csharp
public abstract class Kus
{
    public abstract void Beslen();
}

public interface IUcabilen
{
    void Uc();
}

public class Serce : Kus, IUcabilen
{
    public override void Beslen() => Console.WriteLine("Serçe tohum yiyor");
    public void Uc() => Console.WriteLine("Serçe uçuyor");
}

public class Penguen : Kus
{
    public override void Beslen() => Console.WriteLine("Penguen balık yiyor");
    // Uc() yok, çünkü uçamıyor. Söz de vermiyor.
}

void HepsiniUcur(List<IUcabilen> ucabilenler)   // sadece uçabilenleri kabul ediyor
{
    foreach (var u in ucabilenler)
        u.Uc();
}
```

Artık bir pengueni `HepsiniUcur`'a vermeye çalışırsan **derleme hatası** alırsın. Hata canlıda değil, kod yazarken yakalanıyor.

### İkinci klasik örnek: dikdörtgen ve kare

Mülakatlarda en çok bu sorulur. Matematikte "kare bir dikdörtgendir", yani kalıtım mantıklı görünüyor:

```csharp
public class Dikdortgen
{
    public virtual int Genislik { get; set; }
    public virtual int Yukseklik { get; set; }
    public int Alan() => Genislik * Yukseklik;
}

public class Kare : Dikdortgen
{
    // Karenin kenarları eşit olmalı, o yüzden biri değişince diğeri de değişiyor
    public override int Genislik  { get => base.Genislik;  set { base.Genislik = value; base.Yukseklik = value; } }
    public override int Yukseklik { get => base.Yukseklik; set { base.Genislik = value; base.Yukseklik = value; } }
}
```

Dikdörtgenle çalışan bir metot:

```csharp
void Test(Dikdortgen d)
{
    d.Genislik = 5;
    d.Yukseklik = 4;
    Console.WriteLine(d.Alan());   // dikdörtgenden beklenen: 20
}

Test(new Dikdortgen());   // 20 ✅
Test(new Kare());         // 16 ❌
```

Kareye `Genislik = 5` dendi, sonra `Yukseklik = 4` denince genişlik de 4 oldu. Metot, bir dikdörtgenden beklenen sözü varsaydı: "genişliği ve yüksekliği **birbirinden bağımsız** ayarlayabilirim." Kare bu sözü bozdu.

Ders şu: **Gerçek dünyada "bir türüdür" denmesi, kodda kalıtım için yeterli değil.** Asıl soru, alt sınıfın üst sınıfın bütün **davranışını** koruyup korumadığı. Kare, dikdörtgenin "kenarlar bağımsız değişir" davranışını korumadığı için onun alt sınıfı olmamalı. Çözüm: İkisini ayrı tipler yapmak, ortak bir `ISekil { int Alan(); }` interface'ini uygulatmak.

### Liskov ihlalinin işaretleri

Kodda şunlardan birini görürsen Liskov ihlalinden şüphelen:

1. **Override edilen metotta `NotSupportedException` ya da `NotImplementedException` fırlatmak** (penguen).
2. **Alt sınıfın daha sıkı koşul istemesi:** Üst sınıf her pozitif tutarı kabul ederken alt sınıfın "en az 100 TL" demesi.
3. **Alt sınıfın beklenmeyen bir yan etki yapması** (kare: genişliği ayarlarken yüksekliği de değiştirmesi).
4. **Kodda `if (x is AltSinif)` kontrolleri:** "Bu tip gelirse farklı davran" demek zorunda kalıyorsan, alt sınıf üst sınıfın yerine geçemiyor demektir.

.NET'in kendisinde de bir örnek var: `ReadOnlyCollection<T>`, `IList<T>`'yi uyguluyor ama `Add` çağrılınca `NotSupportedException` fırlatıyor. `IList<T>` bekleyen bir kod ona eleman eklemeye çalışırsa patlıyor. Bu yüzden sonradan `IReadOnlyList<T>` gibi ayrı, küçük interface'ler eklendi. Bir sonraki parça, Interface Segregation, tam olarak bunu anlatıyor.

### 💡 Mülakat notu: Liskov Substitution Principle

"Alt sınıf, üst sınıfın kullanıldığı her yerde programı bozmadan onun yerine kullanılabilmeli." Alt sınıf, üst sınıfın verdiği sözü (davranışını) bozmamalıdır; tip olarak uyması yetmez, davranış olarak da uymalıdır.

**Kuş–penguen:** `Kus.Uc()` varken `Penguen.Uc()` exception fırlatırsa, kuşlarla çalışan kod penguen geldiğinde patlar ve her yere `if (kus is Penguen)` yazılmak zorunda kalınır. Çözüm: uçma yeteneğini `IUcabilen` interface'ine ayırıp sadece uçabilenlere vermek; hata derleme zamanında yakalanır.

**Dikdörtgen–kare:** Kare dikdörtgenden türeyip bir kenarı ayarlanınca diğerini de değiştirirse, "genişliği 5, yüksekliği 4 yap, alan 20 olsun" diyen kod kareyle 16 bulur. Gerçek dünyadaki "bir türüdür" ilişkisi kalıtım için yeterli değildir; alt sınıf üst sınıfın davranışını korumalıdır. Çözüm: ortak bir `ISekil` interface'i ile ayrı tipler.

**İşaretler:** override'da `NotSupportedException` / `NotImplementedException`, alt sınıfın daha sıkı koşul istemesi, beklenmeyen yan etkiler, kodda `if (x is AltSinif)` kontrolleri. .NET örneği: `ReadOnlyCollection<T>` `IList<T>` uygular ama `Add` exception fırlatır; bu yüzden `IReadOnlyList<T>` eklendi.

### 🧪 Alıştırma

```csharp
public class Hesap
{
    public virtual void ParaCek(decimal tutar) { /* bakiyeden düşer */ }
}

public class VadeliHesap : Hesap
{
    public override void ParaCek(decimal tutar)
        => throw new InvalidOperationException("Vadeli hesaptan vade bitmeden para çekilemez");
}
```

Bu tasarım Liskov'u ihlal ediyor mu? Ediyorsa neden, nasıl düzeltirsin?

<details>
<summary>Cevap</summary>

Evet, ihlal ediyor. Override'da exception fırlatmak Liskov ihlalinin en tipik işareti. `Hesap` "benden para çekilebilir" diye söz veriyor, `VadeliHesap` ise bu sözü bozuyor. Hesaplarla çalışan bir kod (`foreach (var h in hesaplar) h.ParaCek(100);`) vadeli hesaba gelince patlıyor.

Çözüm: çekme yeteneğini ayrı bir interface'e almak (bu da bir sonraki parçanın, ISP'nin konusu). Interface'i hesap türüne göre değil (`IVadeli`, `IVadesiz`), **yeteneğe** göre adlandır.

```csharp
public abstract class Hesap
{
    public decimal Bakiye { get; protected set; }
    public void ParaYatir(decimal tutar) => Bakiye += tutar;   // her hesap para kabul eder
}

public interface IParaCekilebilir
{
    void ParaCek(decimal tutar);
}

public class VadesizHesap : Hesap, IParaCekilebilir
{
    public void ParaCek(decimal tutar)
    {
        if (tutar > Bakiye) throw new InvalidOperationException("Yetersiz bakiye");
        Bakiye -= tutar;
    }
}

public class VadeliHesap : Hesap
{
    // ParaCek yok; söz de vermiyor.
}

void ToplucaCek(List<IParaCekilebilir> hesaplar)
{
    foreach (var h in hesaplar) h.ParaCek(100);   // vadeli hesap buraya hiç giremez
}
```

Vadeli hesabı `ToplucaCek`'e vermeye çalışırsan derleme hatası alırsın; sorun canlıda değil, kod yazarken yakalanır. Penguen örneğindeki `IUcabilen` ile aynı çözüm.

"Kod saçma görünüyor" demen de iyi bir sezgi; Liskov ihlalleri genelde tam böyle görünür. Ama gerçek projelerde bu kodlar çok yaygın, çünkü genelde baştan değil, sonradan oluşuyor: Önce sadece vadesiz hesap varken `Hesap.ParaCek` mantıklı. Sonra vadeli hesap ekleniyor ve en kısa yol olarak "exception fırlatırım" deniyor. .NET'in kendi `ReadOnlyCollection<T>`'si de aynı hatayı yapmıştı.

</details>

## 6. parça: I, Interface Segregation Principle (arayüz ayrımı)

**"Hiçbir sınıf, kullanmadığı metotlara bağımlı olmaya zorlanmamalı."**

Yani tek bir büyük, her şeyi içeren interface yerine, **küçük ve odaklı** interface'ler yaz. Her sınıf sadece ihtiyacı olanı uygulasın, her kullanıcı da sadece ihtiyacı olana bağlansın.

### Günlük hayattan

Ofise bir makine alınacak. Satıcı tek bir sözleşme sunuyor: "**Ofis makinesi**: yazdırır, tarar, faks çeker, fotokopi yapar."

- Büyük çok fonksiyonlu cihaz: Hepsini yapıyor, sorun yok.
- Basit, ucuz bir yazıcı: Sadece yazdırabiliyor. Ama "ofis makinesi" sözleşmesini imzalamak zorunda olduğu için "faks çekerim" diye söz vermiş gibi görünüyor. Birisi faks göndermeye çalışınca hiçbir şey olmuyor.

Doğrusu sözleşmeyi parçalamak: "yazdırabilen", "tarayabilen", "faks çekebilen". Basit yazıcı sadece ilkini imzalar; büyük cihaz üçünü birden.

### Kodda

```csharp
// KÖTÜ: şişman interface
public interface IOfisMakinesi
{
    void Yazdir(Belge b);
    void Tara(Belge b);
    void FaksGonder(Belge b, string numara);
}

public class CokFonksiyonluCihaz : IOfisMakinesi
{
    public void Yazdir(Belge b) { /* ... */ }
    public void Tara(Belge b) { /* ... */ }
    public void FaksGonder(Belge b, string numara) { /* ... */ }
}

public class BasitYazici : IOfisMakinesi
{
    public void Yazdir(Belge b) { /* ... */ }
    public void Tara(Belge b) => throw new NotSupportedException();                    // zorla yazıldı
    public void FaksGonder(Belge b, string numara) => throw new NotSupportedException(); // zorla yazıldı
}
```

Tanıdık geldi mi? `NotSupportedException`: bir önceki parçadaki Liskov ihlalinin aynısı. Şişman interface, sınıfları yapamadıkları şeylere söz vermeye zorluyor; bu da Liskov ihlaline yol açıyor. İki prensip bu yüzden birbirine çok yakın.

Küçük interface'lere bölünce:

```csharp
public interface IYazici       { void Yazdir(Belge b); }
public interface ITarayici     { void Tara(Belge b); }
public interface IFaksCihazi   { void FaksGonder(Belge b, string numara); }

public class BasitYazici : IYazici
{
    public void Yazdir(Belge b) { /* ... */ }   // sadece yapabildiği şey
}

public class CokFonksiyonluCihaz : IYazici, ITarayici, IFaksCihazi   // birden fazla interface
{
    public void Yazdir(Belge b) { /* ... */ }
    public void Tara(Belge b) { /* ... */ }
    public void FaksGonder(Belge b, string numara) { /* ... */ }
}
```

Bir sınıfın birden fazla interface uygulayabildiğini C# temellerinde görmüştük; ISP'yi mümkün kılan da bu.

### Kullanan taraf için faydası

ISP sadece interface'i **uygulayan** sınıfı değil, onu **kullanan** sınıfı da ilgilendirir:

```csharp
public class RaporServisi(IYazici yazici)   // sadece yazdırmaya ihtiyacı var
{
    public void RaporBas(Belge rapor) => yazici.Yazdir(rapor);
}
```

`RaporServisi` sadece `IYazici`'ya bağlı. Bunun üç faydası var:

1. **Ona basit yazıcı da, çok fonksiyonlu cihaz da verilebilir.** Şişman interface'e bağlı olsaydı basit yazıcı verilemezdi (verilse bile söz bozulurdu).
2. **Değişiklik dalgası küçülür.** Faks metoduna bir parametre eklenirse sadece faksı kullananlar etkilenir; `RaporServisi` yeniden derlenip test edilmek zorunda kalmaz.
3. **Test kolaylaşır.** Sahte bir yazıcı için tek metot yazarsın; şişman interface'te kullanmadığın üç metodu da boş boş yazman gerekirdi.

### Backend'de nerede karşına çıkar?

Zamanla şişen servis interface'leri çok yaygın:

```csharp
// Zamanla şişmiş
public interface IKullaniciServisi
{
    Kullanici Getir(int id);
    List<Kullanici> Listele();
    void Kaydet(Kullanici k);
    void Sil(int id);
    void SifreSifirla(int id);
    void EpostaDogrula(string token);
    byte[] ExcelRaporu();
    void TopluIceAktar(Stream csv);
}
```

Sadece kullanıcı adını göstermek isteyen bir sayfa bile bu sekiz metotluk sözleşmeye bağlanıyor. Okuma, yazma, kimlik işlemleri ve raporlama ayrı interface'lere bölünebilir (`IKullaniciOkuyucu`, `IKullaniciYazici`, `ISifreIslemleri`, `IKullaniciRaporu`). Okuma ve yazma işlemlerini ayırma fikri, ileride göreceğimiz CQRS'in de çıkış noktalarından biri.

.NET'ten örnek: `IList<T>` hem okuma hem yazma içeriyordu. Sadece okumak isteyen kodlar için `IReadOnlyList<T>` ve `IReadOnlyCollection<T>` eklendi. Koleksiyonlar parçasında gördüğümüz "parametrede en az yeteneği iste" kuralı da ISP'nin uygulaması.

### Abartmamak

Her metot için ayrı interface yazmak da sorun: Onlarca tek metotlu interface arasında kaybolursun. Ölçüt şu: **Bu metotları hep birlikte kullanan biri var mı?** Birlikte kullanılan ve birlikte değişen metotlar aynı interface'te kalabilir. Ayırma sebebi, farklı kullanıcıların farklı alt kümelere ihtiyaç duyması ya da bazı uygulayıcıların bazı metotları yapamaması.

### 💡 Mülakat notu: Interface Segregation Principle

"Hiçbir sınıf kullanmadığı metotlara bağımlı olmaya zorlanmamalı." Tek büyük (şişman) interface yerine küçük, odaklı interface'ler yazılır; her sınıf sadece yapabildiğini uygular, her kullanıcı sadece ihtiyacı olana bağlanır. C#'ta bir sınıf birden fazla interface uygulayabildiği için mümkündür.

Örnek: `IOfisMakinesi { Yazdir; Tara; FaksGonder; }` basit bir yazıcıyı tarama ve faks için `NotSupportedException` fırlatmaya zorlar (bu aynı zamanda Liskov ihlalidir). Çözüm: `IYazici`, `ITarayici`, `IFaksCihazi`; çok fonksiyonlu cihaz üçünü birden uygular.

Faydaları: kullanan sınıf (`RaporServisi(IYazici)`) her uygun uygulamayla çalışır; bir interface'teki değişiklik sadece onu kullananları etkiler; test için sahte uygulama yazmak kolaylaşır. Backend'de zamanla şişen servis interface'leri okuma, yazma, raporlama gibi parçalara bölünür. .NET örneği: `IReadOnlyList<T>` sadece okumak isteyenler için `IList<T>`'den ayrı eklendi.

Abartılmamalı: birlikte kullanılan ve birlikte değişen metotlar aynı interface'te kalabilir; her metoda ayrı interface gereksiz parçalanmadır.

### 🧪 Alıştırma

```csharp
public interface IDosyaDepolama
{
    byte[] Oku(string yol);
    void Yaz(string yol, byte[] icerik);
    void Sil(string yol);
}
```

Bir uygulama, raporları **sadece okunabilen** bir arşiv sisteminden okuyacak; o sisteme yazma ve silme yapılamıyor. Bu interface'i bu durumda nasıl düzenlersin?

<details>
<summary>Cevap</summary>

Yazma ve silme ikisi de içeriği değiştiren işlemler, birlikte değişirler; ayırmana gerek yok. Okuma ise ayrı bir yetenek.

```csharp
public interface IDosyaOkuyucu
{
    byte[] Oku(string yol);
}

public interface IDosyaYazici
{
    void Yaz(string yol, byte[] icerik);
    void Sil(string yol);
}

// Normal depolama: ikisini de yapabiliyor
public class DiskDepolama : IDosyaOkuyucu, IDosyaYazici
{
    public byte[] Oku(string yol) => File.ReadAllBytes(yol);
    public void Yaz(string yol, byte[] icerik) => File.WriteAllBytes(yol, icerik);
    public void Sil(string yol) => File.Delete(yol);
}

// Arşiv: sadece okuyabiliyor, yazma ve silme için söz vermiyor
public class ArsivDepolama : IDosyaOkuyucu
{
    public byte[] Oku(string yol) { /* arşivden oku */ return Array.Empty<byte>(); }
}

// Rapor okuyan servis sadece okumaya bağlı; ona disk de arşiv de verilebilir
public class RaporServisi(IDosyaOkuyucu okuyucu)
{
    public byte[] RaporGetir(string ad) => okuyucu.Oku($"raporlar/{ad}.pdf");
}
```

Bir ek: Hem okuyup hem yazan kodlar için iki interface'i birden istemek uzun görünüyorsa, ikisini birleştiren bir interface tanımlayabilirsin. Interface'ler başka interface'lerden türeyebilir:

```csharp
public interface IDosyaDepolama : IDosyaOkuyucu, IDosyaYazici { }

public class DiskDepolama : IDosyaDepolama { /* üç metot */ }
```

Bu şekilde hem eski `IDosyaDepolama`'yı kullanan kodlar bozulmuyor, hem de sadece okumak isteyenler daha küçük interface'e bağlanabiliyor.

</details>

## 7. parça: D, Dependency Inversion Principle (bağımlılığın tersine çevrilmesi)

İki cümleden oluşur:

1. **Üst seviye modüller alt seviye modüllere bağlı olmamalı; ikisi de soyutlamalara bağlı olmalı.**
2. **Soyutlamalar detaylara bağlı olmamalı; detaylar soyutlamalara bağlı olmalı.**

İlk okumada karışık geliyor; somutlaştıralım.

- **Üst seviye modül:** İşin **ne** olduğunu anlatan kod. "Sipariş tamamlanınca müşteriye bildirim gönder." İş kuralı.
- **Alt seviye modül:** İşin **nasıl** yapıldığını anlatan kod. "SMTP sunucusuna bağlan, şu port, şu şifre." Teknik detay.

### Günlük hayattan

Bir lamba düşün.

- **Kötü tasarım:** Lambanın kablosu doğrudan duvarın içindeki tesisata **lehimlenmiş**. Lambayı başka odaya taşımak ya da başka bir lambayla değiştirmek için duvarı açman gerekiyor. Lamba belirli bir tesisata bağımlı.
- **İyi tasarım:** Arada bir **priz** var. Lamba "standart bir fişe" uyuyor, duvar da "standart bir prize" uyuyor. İkisi birbirini tanımıyor; ikisi de sadece standarda (soyutlamaya) bağlı. Lambayı istediğin prize takabilir, prize istediğin lambayı takabilirsin.

Prizin standardını belirleyen kim? Elektrik tesisatçısı değil, kullanan taraf: Cihazlar standart fişi istiyor, tesisat ona uyuyor. **Kural kullananın tarafından konuyor, detay ona uyuyor.**

### Kodda

```csharp
// KÖTÜ: iş kuralı, teknik detaya doğrudan bağlı
public class SiparisServisi                      // üst seviye: iş kuralı
{
    private readonly SmtpMailGonderici _mail = new SmtpMailGonderici();   // alt seviye: teknik detay

    public void Tamamla(Siparis s)
    {
        // ... sipariş işlemleri ...
        _mail.Gonder(s.MusteriEmail, "Siparişiniz alındı");
    }
}
```

Bağımlılık yönü:

```
SiparisServisi  ───►  SmtpMailGonderici
  (iş kuralı)         (teknik detay)
```

Sorunlar (lehimli lamba):

- Mail sağlayıcısı değişirse **iş kuralı sınıfını** açıp değiştirmen gerekiyor.
- `SiparisServisi`'ni test ettiğin her seferde gerçek mail gidiyor.
- İş kuralı, teknik bir detayın arkasında esir kalıyor.

Düzeltilmiş hali:

```csharp
// Soyutlama: iş kuralının ihtiyacını anlatıyor
public interface IBildirimGonderici
{
    void Gonder(string alici, string mesaj);
}

// Üst seviye: sadece soyutlamayı biliyor
public class SiparisServisi(IBildirimGonderici bildirim)
{
    public void Tamamla(Siparis s)
    {
        // ... sipariş işlemleri ...
        bildirim.Gonder(s.MusteriEmail, "Siparişiniz alındı");
    }
}

// Alt seviye: soyutlamaya uyuyor
public class SmtpMailGonderici : IBildirimGonderici
{
    public void Gonder(string alici, string mesaj) { /* SMTP detayları */ }
}
```

Bağımlılık yönü:

```
SiparisServisi  ───►  IBildirimGonderici  ◄───  SmtpMailGonderici
  (iş kuralı)          (soyutlama, priz)         (teknik detay)
```

Artık iki taraf da ortadaki soyutlamaya bağlı; birbirlerini tanımıyorlar.

### "Tersine çevirme" nerede?

İlk şemada ok, iş kuralından teknik detaya gidiyordu. İkincide teknik detaydaki ok **tersine dönüp** soyutlamaya bakıyor: Artık `SmtpMailGonderici`, `IBildirimGonderici`'ye bağlı.

İşin püf noktası, **interface'in kime ait olduğu**. `IBildirimGonderici`'yi iş kuralının ihtiyacına göre tasarlıyorsun ("bir alıcıya mesaj gönder"), SMTP'nin ne sunduğuna göre değil. Prizdeki gibi: standardı kullanan belirliyor, detay ona uyuyor.

Katmanlı projelerde bunun somut karşılığı:

- `IBildirimGonderici` iş kurallarının olduğu **Application** katmanında tanımlanır.
- `SmtpMailGonderici` teknik detayların olduğu **Infrastructure** katmanında, bu interface'i uygular.
- Application, Infrastructure'ı hiç referans etmez; Infrastructure, Application'ı referans eder.

Mimari konusunda göreceğimiz Clean Architecture'ın temeli tam olarak bu.

### DIP, DI ve IoC: mülakatta sık karıştırılır

Üç terim birbirine çok benzediği için mülakatta "farkı nedir?" diye sorulabilir:

| Terim | Ne? | Tür |
| --- | --- | --- |
| **DIP** (Dependency Inversion Principle) | "Somut sınıflara değil, soyutlamalara bağlı ol." | **Prensip** (tasarım kuralı) |
| **DI** (Dependency Injection) | Bağımlılığı sınıfın içinde `new` ile oluşturmak yerine dışarıdan (genelde constructor'dan) vermek. | **Teknik** (DIP'i uygulamanın yolu) |
| **IoC** (Inversion of Control) | Nesneleri oluşturma ve birbirine bağlama kontrolünün senden alınıp bir framework'e (DI container'a) verilmesi. | **Genel fikir** (DI container bunun bir örneği) |

Kısaca: **DIP ne yapman gerektiğini söyler, DI bunu nasıl yapacağını gösterir, IoC container da bu işi senin yerine yapar.** Önceki mail örneğinde konuştuğumuz `builder.Services.AddScoped<IMailService, SmtpMailService>()` satırı bu üçünün buluştuğu yer.

Dikkat: DI kullanmak DIP'e uyduğun anlamına gelmez. `SiparisServisi(SmtpMailGonderici mail)` diye somut sınıfı constructor'dan alırsan DI yapmış olursun ama DIP'i yine ihlal edersin, çünkü hâlâ somut sınıfa bağlısın.

### 💡 Mülakat notu: Dependency Inversion Principle

"Üst seviye modüller (iş kuralları) alt seviye modüllere (teknik detaylar) bağlı olmamalı; ikisi de soyutlamalara bağlı olmalı. Soyutlamalar detaylara değil, detaylar soyutlamalara bağlı olmalı." Benzetme: lamba tesisata lehimlenmez, ikisi de standart prize (soyutlamaya) uyar.

Örnek: `SiparisServisi` içinde `new SmtpMailGonderici()` yazmak iş kuralını teknik detaya bağlar; sağlayıcı değişince iş kuralı değişir ve test sırasında gerçek mail gider. Çözüm: `IBildirimGonderici` interface'i; `SiparisServisi` ona bağlıdır, `SmtpMailGonderici` onu uygular. Bağımlılık oku tersine döner: detay soyutlamaya bağlanır. Interface iş kuralının ihtiyacına göre tasarlanır ve onun katmanında (Application) durur; uygulaması Infrastructure'dadır. Clean Architecture bunun üzerine kuruludur.

**DIP / DI / IoC:** DIP prensiptir (soyutlamaya bağlı ol). DI tekniktir (bağımlılığı dışarıdan, genelde constructor'dan ver). IoC, nesne oluşturma ve bağlama kontrolünün framework'e verilmesidir (DI container). DI kullanmak tek başına DIP'e uymak demek değildir; somut sınıfı enjekte etmek DIP'i yine ihlal eder.

### 🧪 Alıştırma

```csharp
public class RaporServisi
{
    private readonly SqlRaporRepository _repo;

    public RaporServisi(SqlRaporRepository repo)
    {
        _repo = repo;
    }
}
```

Bu sınıf dependency injection kullanıyor. DIP'e uyuyor mu? Uymuyorsa neden, nasıl düzeltirsin?

<details>
<summary>Cevap</summary>

Uymuyor. Bu soru tam da bu tuzağı ölçmek için sorulur.

Kod **DI kullanıyor**, çünkü repository'yi kendisi `new` ile oluşturmuyor, constructor'dan alıyor. Ama **DIP'e uymuyor**, çünkü aldığı şey somut bir sınıf: `SqlRaporRepository`.

Lamba benzetmesiyle: Lambayı tesisata lehimlemedin, fişle taktın; bu güzel. Ama fiş sadece **belirli bir marka prize** uyuyor. Başka bir prize takmak istersen lambayı değiştirmen gerekiyor. Lamba hâlâ belirli bir tesisata bağlı.

Kodda bunun sonuçları:

- Veritabanı SQL Server'dan PostgreSQL'e geçerse `RaporServisi`'ni açıp `SqlRaporRepository`'yi değiştirmen gerekir.
- `RaporServisi`'ni test ederken sahte bir repository veremezsin, çünkü constructor sadece `SqlRaporRepository` kabul ediyor; her testte gerçek veritabanı lazım.

Düzeltmesi, constructor'ın somut sınıf yerine bir **soyutlama** istemesi:

```csharp
public interface IRaporRepository
{
    List<Rapor> Listele();
}

public class SqlRaporRepository : IRaporRepository
{
    public List<Rapor> Listele() { /* SQL sorgusu */ return new(); }
}

public class RaporServisi
{
    private readonly IRaporRepository _repo;   // somut sınıf değil, interface

    public RaporServisi(IRaporRepository repo)
    {
        _repo = repo;
    }
}

// Program.cs
builder.Services.AddScoped<IRaporRepository, SqlRaporRepository>();
```

Değişen tek şey constructor parametresinin tipi, ama artık:

- PostgreSQL'e geçince yeni bir `PostgreRaporRepository : IRaporRepository` yazıp sadece kayıt satırını değiştiriyorsun; `RaporServisi`'ne dokunmuyorsun.
- Testte sahte bir `IRaporRepository` verebiliyorsun.

Kural: **DI, bağımlılığın nasıl geldiğiyle ilgili (dışarıdan). DIP, bağımlılığın ne olduğuyla ilgili (soyutlama).** İkisi birlikte olunca işe yarıyor.

</details>

## 8. parça: Design pattern nedir, türleri

### Design pattern nedir?

**Yazılımda sık karşılaşılan problemlere, zamanla kendini kanıtlamış, isim verilmiş çözüm kalıpları.** Hazır kod değil, bir **tarif**: "Bu tür bir problemle karşılaşırsan, kabaca şu yapıyı kur."

Günlük hayattan: Mimarlıkta "avlu", "koridor", "giriş holü" gibi kalıplar var. Her binada farklı inşa edilir, ama mimar "buraya bir avlu koyalım" dediğinde herkes ne kastettiğini anlar. Design pattern'ler de yazılımcılar için böyle **ortak bir dil**: "Burada Strategy kullanalım" dendiğinde, uzun açıklamaya gerek kalmadan herkes ne yapılacağını anlar.

En bilinen kaynak, 1994'te yayımlanan *Design Patterns* kitabı. Dört yazarı olduğu için **Gang of Four (GoF)** diye anılır ve 23 pattern tanımlar. Hepsini bilmen gerekmez; junior mülakatında birkaçını iyi bilmek ve **kendi kodundan örnek verebilmek** yeterli.

### Üç tür

| Tür | Hangi soruya cevap verir? | Örnekler |
| --- | --- | --- |
| **Creational (oluşturma)** | Nesneler **nasıl oluşturulur**? | Singleton, Factory, Builder |
| **Structural (yapısal)** | Nesneler/sınıflar **nasıl bir araya getirilir**? | Decorator, Adapter, Facade |
| **Behavioral (davranışsal)** | Nesneler **nasıl iletişim kurar**, sorumluluk nasıl paylaşılır? | Strategy, Observer, Mediator |

Kısa tanımlar (sadece adını duyduğunda tanıman için):

- **Builder:** Çok parametreli karmaşık bir nesneyi adım adım kurmak. `new StringBuilder().Append(...).Append(...)` ya da ASP.NET Core'daki `WebApplication.CreateBuilder(...)` bunun örneği.
- **Adapter:** Uyumsuz iki arayüzü birbirine bağlamak. Günlük hayattaki karşılığı priz adaptörü: Avrupa fişini Türkiye prizine takmanı sağlar. Kodda, dışarıdan gelen bir kütüphaneyi kendi interface'ine uydurmak.
- **Facade:** Karmaşık bir alt sistemin önüne sade bir giriş koymak. Otel resepsiyonu gibi: Temizlik, oda servisi, taksi için ayrı ayrı uğraşmazsın, resepsiyona söylersin.
- **Observer:** Bir nesnede bir şey olunca, ona abone olanlara haber verilmesi. Bunu zaten biliyorsun: **C#'taki `event` tam olarak Observer pattern'ı.** Kargo teslim edilince SMS ve fatura abonelerinin çalışması.

Ayrıntılı göreceklerimiz: **Singleton, Factory** (creational), **Decorator** (structural), **Strategy** (behavioral), bir de backend'e özgü **Repository ve Unit of Work**.

### Az bilinen ama önemli bir nokta

Pattern'leri öğrendikten sonra **her yere pattern koyma** isteği doğar. Bu da bir sorun: Basit bir problemi pattern'lerle sarmak, kodu gereksiz karmaşık hale getirir. Pattern'ler **gerçekten yaşadığın bir problemi** çözmek için kullanılır, "kod daha profesyonel görünsün" diye değil.

Mülakatta "hangi pattern'leri kullandın?" sorusuna isim saymak yerine şöyle cevap vermek çok daha güçlü: "Ödeme yöntemleri sürekli artıyordu ve `if` zinciri büyüyordu; Strategy ile her yöntemi ayrı sınıfa aldım." Yani **problem → pattern → sonuç.**

Bir de **anti-pattern** kavramı var: Çözüm gibi görünen ama sorun yaratan kalıplar. Örneğin her şeyi yapan dev bir sınıf (**God Object**), SRP'yi ihlal eden yapının adı. Bir sonraki parçada göreceğimiz Singleton da, yanlış kullanıldığında anti-pattern sayılan pattern'lerin en bilineni.

### 💡 Mülakat notu: Design pattern nedir, türleri

Design pattern, sık karşılaşılan bir tasarım problemine kendini kanıtlamış, isim verilmiş çözüm kalıbıdır; hazır kod değil, tariftir. Ortak bir dil sağlar. En bilinen kaynak Gang of Four'un (GoF) 23 pattern'idir.

- **Creational (oluşturma):** Nesnelerin nasıl oluşturulduğu. Singleton, Factory, Builder.
- **Structural (yapısal):** Nesnelerin nasıl bir araya getirildiği. Decorator, Adapter (uyumsuz arayüzleri bağlamak, priz adaptörü), Facade (karmaşık alt sisteme sade giriş, otel resepsiyonu).
- **Behavioral (davranışsal):** Nesnelerin nasıl iletişim kurduğu. Strategy, Observer (C#'taki `event`), Mediator.

Pattern'ler gerçek bir problemi çözmek için kullanılır; gereksiz yere kullanmak kodu karmaşıklaştırır. Mülakatta "problem → pattern → sonuç" şeklinde kendi kodundan örnek vermek, isim saymaktan güçlüdür. Anti-pattern: çözüm gibi görünüp sorun yaratan kalıp (ör. God Object).

### 🧪 Alıştırma

Şu üç durumda hangi pattern akla gelir?

1. Projede kullandığın bir SMS kütüphanesinin metodu `SendSms(phone, text)`, ama senin kodun `IBildirimGonderici.Gonder(alici, mesaj)` bekliyor.
2. Kullanıcı sipariş verince stok, muhasebe ve kargo modüllerinin haberdar olması gerekiyor; sipariş modülü bunları tanımamalı.
3. Kargo ücreti; standart, hızlı ve soğuk zincir için farklı hesaplanıyor ve yeni türler eklenecek.

<details>
<summary>Cevap</summary>

2 ve 3 doğru: **Observer** ve **Strategy**. (Adı "observable" değil, **Observer**: "gözlemci".)

1 ise **Adapter**. Priz adaptörü örneğini hatırla: Elindeki fiş (SMS kütüphanesi) duvardaki prize (senin interface'in) uymuyor. İkisini de değiştirmeden araya bir adaptör koyuyorsun.

Kütüphanenin metodunu değiştiremezsin, çünkü kod sana ait değil. Kendi interface'ini de değiştirmek istemezsin, çünkü bütün kodun ona bağlı. Çözüm, ikisinin arasına çeviri yapan küçük bir sınıf koymak:

```csharp
// Senin interface'in (değiştirmek istemiyorsun)
public interface IBildirimGonderici
{
    void Gonder(string alici, string mesaj);
}

// Dışarıdan gelen kütüphane (değiştiremiyorsun)
public class NetgsmClient
{
    public void SendSms(string phone, string text) { /* ... */ }
}

// Adapter: senin interface'ini uyguluyor, işi kütüphaneye çevirip veriyor
public class NetgsmAdapter : IBildirimGonderici
{
    private readonly NetgsmClient _client = new();

    public void Gonder(string alici, string mesaj)
        => _client.SendSms(phone: alici, text: mesaj);   // senin dilinden kütüphanenin diline çeviri
}

builder.Services.AddScoped<IBildirimGonderici, NetgsmAdapter>();
```

Kodun geri kalanı hâlâ sadece `IBildirimGonderici`'yi tanıyor. Yarın SMS sağlayıcısını değiştirirsen sadece yeni bir adapter yazıyorsun. Az önceki DIP örneğindeki `SmtpMailGonderici` da aslında SMTP kütüphanesi için bir adapter'dı.

</details>

## 9. parça: Singleton

**Bir sınıftan uygulama boyunca yalnızca tek bir nesne oluşturulmasını garanti etmek ve o nesneye her yerden aynı yoldan erişilmesini sağlamak.**

Mülakatlarda en çok sorulan pattern bu. Genelde iki soru gelir: "Thread-safe singleton nasıl yazılır?" ve "Singleton neden kötü sayılır?"

### Günlük hayattan

Bir ofiste **tek bir yazıcı kuyruğu** var. Herkes çıktısını aynı kuyruğa gönderiyor, yazıcı sırayla basıyor. Her çalışan kendi kuyruğunu oluştursaydı, çıktılar birbirine karışır, yazıcı aynı anda iki işi basmaya çalışırdı.

Kodda da bazı şeylerin uygulama boyunca **tek** olması mantıklı: ayar okuyucu, bellek içi cache, log yazıcısı, bağlantı havuzu.

### Adım 1: Normalde ne oluyor?

Bir sınıftan her `new` dediğinde **yeni bir nesne** oluşur:

```csharp
public class Ayarlar
{
    public Ayarlar()
    {
        Console.WriteLine("Ayar dosyası okundu");   // diyelim bu iş 2 saniye sürüyor
    }
}

var a = new Ayarlar();   // "Ayar dosyası okundu"
var b = new Ayarlar();   // "Ayar dosyası okundu" (tekrar!)
var c = new Ayarlar();   // "Ayar dosyası okundu" (tekrar!)
```

Üç ayrı nesne oluştu, dosya üç kez okundu. Ama ayar dosyası değişmiyor; bunu bir kez okumak yeterli. Uygulamanın 50 farklı yerinde `new Ayarlar()` denirse dosya 50 kez okunur.

**İstediğimiz:** Bu sınıftan **sadece bir tane** nesne olsun, herkes o tek nesneyi kullansın.

### Adım 2: Başkalarının `new` yazmasını engellemek

Herkes istediği gibi `new Ayarlar()` yazabildiği sürece "tek nesne" garantisi veremeyiz. İlk iş, dışarıdan `new` yazılmasını yasaklamak.

Bunun yolu, constructor'ı **`private`** yapmak:

```csharp
public class Ayarlar
{
    private Ayarlar()   // public yerine private
    {
        Console.WriteLine("Ayar dosyası okundu");
    }
}

var a = new Ayarlar();   // DERLEME HATASI: constructor private
```

`private`, "sadece bu sınıfın içinden erişilebilir" demekti. Constructor private olunca **sınıfın dışından** kimse nesne oluşturamaz. Sadece `Ayarlar` sınıfı kendi içinden `new Ayarlar()` diyebilir.

Ama şimdi yeni bir sorun var: Kimse nesne oluşturamıyorsa, ayarları nasıl kullanacağız?

### Adım 3: Tek nesneyi sınıfın kendisi oluşturup herkese versin

Dışarıdan kimse nesne oluşturamıyor; o zaman nesneyi **sınıfın kendisi** oluşturacak ve isteyen herkese **aynı nesneyi** verecek.

Bunun için bir şey lazım: **`static`**.

#### Kısa bir hatırlatma: static nedir?

Normal bir alan **her nesneye aittir**; her nesnenin kendi kopyası olur. `static` bir alan ise **sınıfın kendisine aittir**: kaç nesne olursa olsun tek bir kopyası vardır ve nesne oluşturmadan, sınıfın adıyla erişilir.

```csharp
Console.WriteLine(Math.PI);   // Math'ten nesne oluşturmadık, sınıfın adıyla eriştik: static
```

#### Singleton'ın tamamı

```csharp
public class Ayarlar
{
    private static Ayarlar? _ornek;   // tek nesne burada saklanacak (sınıfa ait, tek kopya)

    private Ayarlar()                 // dışarıdan new yasak
    {
        Console.WriteLine("Ayar dosyası okundu");
    }

    public static Ayarlar Ornek       // dışarıya açılan tek kapı
    {
        get
        {
            if (_ornek == null)           // daha önce oluşturulmadıysa
                _ornek = new Ayarlar();   // oluştur (sınıfın içindeyiz, new yazabiliriz)
            return _ornek;                // her seferinde aynı nesneyi ver
        }
    }
}
```

Kullanımı, adım adım ne olduğuyla:

```csharp
var a = Ayarlar.Ornek;
// _ornek null → new Ayarlar() çalışır → ekrana "Ayar dosyası okundu" → nesne _ornek'e kaydedilir → a'ya verilir

var b = Ayarlar.Ornek;
// _ornek artık null değil → yeni nesne OLUŞTURULMAZ → aynı nesne b'ye verilir (ekrana bir şey yazmaz)

var c = Ayarlar.Ornek;
// yine aynı nesne

Console.WriteLine(ReferenceEquals(a, c));   // True: a, b, c aynı nesneyi gösteriyor
```

Dosya **bir kez** okundu. Uygulamanın neresinden `Ayarlar.Ornek` istenirse istensin aynı nesne geliyor.

Özetle Singleton iki parçadan oluşuyor:

1. **`private` constructor:** Dışarıdan `new` yazılamasın.
2. **`static` alan + `static` özellik:** Tek nesneyi sınıf kendisi tutsun ve herkese aynısını versin.

### Adım 4: Gizli hata, iki kişi aynı anda gelirse

Şu satıra dikkat:

```csharp
if (_ornek == null)
    _ornek = new Ayarlar();
```

Uygulamada tek kişi varken sorun yok. Ama bir web uygulamasında **aynı anda** birçok istek gelir ve her biri ayrı bir thread'de çalışır. Uygulama yeni açılmış, iki istek tam aynı anda `Ayarlar.Ornek` istesin:

| Zaman | Thread A | Thread B | `_ornek` |
| --- | --- | --- | --- |
| 1 | `_ornek == null` mı? **Evet** | | null |
| 2 | | `_ornek == null` mı? **Evet** (A daha oluşturmadı) | null |
| 3 | `new Ayarlar()` → "Ayar dosyası okundu" | | 1. nesne |
| 4 | | `new Ayarlar()` → "Ayar dosyası okundu" | 2. nesne (1.'nin üstüne yazdı) |

Sonuç: **İki nesne oluştu**, dosya iki kez okundu. A ile B farklı nesneler kullanıyor. "Tek nesne" garantisi bozuldu.

Bu, thread konusundaki banka hesabı örneğinin aynısı: "önce kontrol et, sonra yap" iki ayrı adım ve iki thread arasına girebiliyor.

#### Çözüm: `Lazy<T>`

En kolay ve önerilen çözüm, bu işi .NET'in hazır `Lazy<T>` sınıfına bırakmak:

```csharp
public class Ayarlar
{
    private static readonly Lazy<Ayarlar> _ornek = new(() => new Ayarlar());

    private Ayarlar()
    {
        Console.WriteLine("Ayar dosyası okundu");
    }

    public static Ayarlar Ornek => _ornek.Value;
}
```

`Lazy<T>` iki şey yapıyor:

- **Tembel (lazy):** Nesneyi hemen değil, biri ilk kez `.Value` istediğinde oluşturuyor.
- **Thread-safe:** Aynı anda kaç thread gelirse gelsin, içeride kilit kullanarak nesneyi **sadece bir kez** oluşturuyor.

Kısacası yukarıdaki `if` kontrolünü, araya kimse giremeyecek şekilde senin yerine yapıyor.

(Bunu elle `lock` ile yazmanın yolu da var, adı **double-checked locking**. Mülakatta "Lazy kullanırım, elle yazmam gerekirse lock ile iki kez kontrol ederim" demen yeterli. Aşağıdaki Ek bölümünde var.)

### Adım 5: Singleton neden kötü sayılır, gerçekte ne yapıyoruz?

Elle yazılan Singleton çalışıyor, ama gerçek projelerde iki büyük sorun çıkarıyor.

#### Sorun 1: Bağımlılık gizli kalıyor

```csharp
public class RaporServisi
{
    public void RaporOlustur()
    {
        var adres = Ayarlar.Ornek.VeritabaniAdresi;   // metodun ortasında, gizlice
        // ...
    }
}
```

`RaporServisi`'ne dışarıdan bakan biri, onun `Ayarlar`'a bağlı olduğunu göremez. Constructor'da hiçbir şey yok; bağımlılık metodun içine saklanmış.

#### Sorun 2: Test edemiyorsun

`RaporServisi`'ni test etmek istiyorsun ve testte ayarların **sahte** bir veritabanını göstermesini istiyorsun. Ama `Ayarlar.Ornek` her zaman **gerçek** ayar dosyasını okuyan o tek nesneyi döndürüyor. Araya girip "testte başka ayar kullan" diyemiyorsun.

İkisi de aynı yere çıkıyor: Kod, somut `Ayarlar` sınıfına doğrudan yapışmış. SOLID'deki D (Dependency Inversion) ihlali.

#### Gerçek projede ne yapıyoruz?

"Uygulama boyunca tek nesne olsun" işini sınıfın kendisine değil, **DI container'a** veriyoruz:

```csharp
// 1. Normal bir interface ve normal bir sınıf: private constructor yok, static yok
public interface IAyarlar
{
    string VeritabaniAdresi { get; }
}

public class Ayarlar : IAyarlar
{
    public Ayarlar() => Console.WriteLine("Ayar dosyası okundu");
    public string VeritabaniAdresi => "Server=...";
}

// 2. Program.cs: "bundan uygulama boyunca tek bir tane olsun"
builder.Services.AddSingleton<IAyarlar, Ayarlar>();

// 3. Kullanan sınıf constructor'dan istiyor
public class RaporServisi(IAyarlar ayarlar)
{
    public void RaporOlustur()
    {
        var adres = ayarlar.VeritabaniAdresi;
    }
}
```

`AddSingleton` dediğin için DI container `Ayarlar`'dan **bir kez** nesne oluşturuyor ve onu isteyen herkese **aynı nesneyi** veriyor. Sonuç elle yazılan Singleton'la aynı: dosya bir kez okunuyor. Ama:

- Bağımlılık constructor'da **görünüyor**.
- Testte sahte bir `IAyarlar` verebiliyorsun: `new RaporServisi(new SahteAyarlar())`.
- `Ayarlar` normal bir sınıf; tek olup olmadığını bilmiyor bile. Bu kararı `Program.cs` veriyor.

| | Elle yazılan Singleton | `AddSingleton` |
| --- | --- | --- |
| Tek olmasını kim sağlıyor? | Sınıfın kendisi | DI container |
| Nasıl kullanılıyor? | `Ayarlar.Ornek` (gizli) | Constructor'dan (görünür) |
| Testte sahte verilebilir mi? | Hayır | Evet |

Mülakatta özet cevap: **"Singleton bir sınıftan tek nesne olmasını sağlar; private constructor ve static üyeyle yazılır, thread-safe olması için `Lazy<T>` kullanılır. Ama gizli bağımlılık yarattığı ve test etmeyi zorlaştırdığı için anti-pattern sayılır; ASP.NET Core'da bunun yerine `AddSingleton` ile DI container'a bırakırım."**

### Ek: Lazy<T> dışındaki thread-safe yazımlar

#### Thread-safe hali 1: lock

```csharp
public class Ayarlar
{
    private static Ayarlar? _ornek;
    private static readonly object _kilit = new();

    private Ayarlar() { }

    public static Ayarlar Ornek
    {
        get
        {
            if (_ornek == null)              // 1. kontrol: zaten varsa kilide hiç girme (hızlı yol)
            {
                lock (_kilit)
                {
                    if (_ornek == null)      // 2. kontrol: kilidi beklerken başkası oluşturmuş olabilir
                        _ornek = new Ayarlar();
                }
            }
            return _ornek;
        }
    }
}
```

Buna **double-checked locking** denir. Neden iki kontrol?

- **Dıştaki:** Nesne bir kez oluştuktan sonra her erişimde kilit almak gereksiz ve yavaş olur. Nesne zaten varsa kilide hiç girmeden döner.
- **İçteki:** Thread A ve B ikisi de dış kontrolü geçip kilitte sıraya girebilir. A oluşturup çıkınca B kilide girer; içteki kontrol olmasaydı B de bir nesne oluştururdu.

Doğru çalışır ama yazması kolay hata yapılan bir kod. C#'ta bunun daha temiz yolları var.

#### Thread-safe hali 3: static readonly

```csharp
public class Ayarlar
{
    public static readonly Ayarlar Ornek = new Ayarlar();
    private Ayarlar() { }
}
```

.NET, static alanların **bir kez** ve thread-safe şekilde başlatılmasını garanti eder. En kısa yol. Farkı: Nesne tam olarak ne zaman oluşacağı daha az kontrollü (sınıfa ilk erişildiğinde). Pahalı bir nesne değilse bu da yeterli.

### Ek: Lazy ve eager başlatma

İkisi de "bir şey **ne zaman** oluşturulur/yüklenir?" sorusunun cevabı.

- **Eager (hevesli, erken):** Hemen, en başta oluştur; lazım olsa da olmasa da.
- **Lazy (tembel, geç):** İlk kez gerçekten lazım olduğunda oluştur; hiç lazım olmazsa hiç oluşturma.

##### Günlük hayattan

Bir otelin kahvaltısı:

- **Eager:** Açık büfe. Mutfak sabah 6'da bütün yemekleri hazırlıyor. Misafir geldiğinde hazır, hemen alıyor. Ama kimse gelmezse yemekler boşa gidiyor.
- **Lazy:** Sipariş üzerine. Misafir gelip istediğinde pişiriliyor. Kimse istemezse hiçbir şey harcanmıyor, ama ilk gelen biraz bekliyor.

##### Singleton'da

```csharp
// EAGER: sınıf ilk kullanıldığı anda nesne hemen oluşturulur
public class Ayarlar
{
    public static readonly Ayarlar Ornek = new Ayarlar();
    private Ayarlar() => Console.WriteLine("Ayar dosyası okundu");
}

// LAZY: biri .Value isteyene kadar oluşturulmaz
public class Ayarlar2
{
    private static readonly Lazy<Ayarlar2> _ornek = new(() => new Ayarlar2());
    public static Ayarlar2 Ornek => _ornek.Value;
    private Ayarlar2() => Console.WriteLine("Ayar dosyası okundu");
}
```

İkisi de thread-safe, ikisinde de tek nesne var. Fark sadece **zamanlama**.

| | Eager | Lazy |
| --- | --- | --- |
| Ne zaman oluşur? | Hemen, en başta | İlk ihtiyaç anında |
| Hiç kullanılmazsa? | Yine de oluşmuş olur (boşa maliyet) | Hiç oluşmaz |
| İlk kullanımda bekleme var mı? | Yok, zaten hazır | Var, o anda oluşturuluyor |
| Ne zaman tercih edilir? | Nesne ucuzsa ya da kesin kullanılacaksa | Nesne pahalıysa ve kullanılmayabilirse |

##### Bunu tekrar göreceksin

Aynı kavram **EF Core**'da da karşına çıkacak, bu sefer ilişkili verilerin yüklenmesiyle ilgili:

- **Eager loading:** Kargoyu çekerken hareketlerini de **aynı anda** çek (`Include`).
- **Lazy loading:** Kargoyu çek, hareketlerine **dokunduğun anda** ayrıca veritabanına git.

Lazy loading orada meşhur **N+1 problemine** yol açabiliyor; 5. konuda detaylı göreceğiz. Fikir aynı: Eager hemen hazırlar, lazy ihtiyaç anına kadar bekler.

##### 💡 Mülakat notu: Lazy ve eager

**Eager:** Bir şey en başta, ihtiyaç olsun olmasın oluşturulur/yüklenir; ilk kullanımda bekleme yoktur ama kullanılmazsa maliyet boşa gider. **Lazy:** İlk gerçek ihtiyaç anında oluşturulur; kullanılmazsa hiç maliyet çıkmaz ama ilk kullanımda bekleme olur.

Singleton'da `static readonly` alan eager, `Lazy<T>` lazy başlatmadır; ikisi de thread-safe'tir. Pahalı ve kullanılmayabilecek nesneler için lazy, ucuz ya da kesin kullanılacak nesneler için eager tercih edilir. Aynı kavram EF Core'da ilişkili verilerin yüklenmesinde de geçer: eager loading (`Include`) ve lazy loading (N+1 riski).

### 🧪 Alıştırma

```csharp
builder.Services.AddSingleton<SayacServisi>();

public class SayacServisi
{
    private int _istekSayisi = 0;
    public void Artir() => _istekSayisi++;
    public int Getir() => _istekSayisi;
}
```

Her HTTP isteğinde `Artir()` çağrılıyor. Yoğun trafikte bu kodda ne sorun çıkar, nasıl düzeltirsin?

<details>
<summary>Cevap</summary>

Çözüm **`Interlocked`**. Sorun da **race condition**.

Bütün istekler aynı nesneyi kullandığı için `_istekSayisi++` aynı anda birçok thread tarafından çalıştırılıyor. Thread konusunda gördüğümüz gibi `++` aslında üç adım: **oku, bir ekle, geri yaz.** İki thread aynı anda 5'i okur, ikisi de 6 yazar; iki istek geldiği halde sayaç sadece bir arttı. Yoğun trafikte sayaç gerçek istek sayısının gerisinde kalır.

Düzeltmesi:

```csharp
public class SayacServisi
{
    private int _istekSayisi = 0;
    public void Artir() => Interlocked.Increment(ref _istekSayisi);    // oku-ekle-yaz tek, bölünmez adım
    public int Getir() => Volatile.Read(ref _istekSayisi);             // en güncel değeri oku
}
```

Tek bir sayıyı artırdığımız için `lock`'a gerek yok, `Interlocked` yeterli ve daha hızlı. İçeride birden fazla değişkeni birlikte değiştirseydik (bir sayaç ve bir liste gibi) `lock` gerekirdi.

Buradaki asıl ders: **Singleton (ya da `AddSingleton`) nesne bütün istekler arasında paylaşılır; içinde değişen bir durum varsa thread-safe olmak zorunda.** Mülakatta bu ikisini birbirine bağlayabilmek güzel bir artı.

</details>

### 💡 Mülakat notu: Singleton

Singleton, bir sınıftan uygulama boyunca tek bir nesne oluşturulmasını ve ona tek bir yoldan erişilmesini garanti eder: `private` constructor + tek örneği tutan `static` üye.

**Thread safety:** `if (_ornek == null) _ornek = new ...` check-then-act'tir; iki thread aynı anda gelirse iki nesne oluşur. Çözümler:
- **Double-checked locking:** Dışta kilitsiz kontrol (performans), `lock` içinde tekrar kontrol (kilidi beklerken başkası oluşturmuş olabilir).
- **`Lazy<T>` (önerilen):** `private static readonly Lazy<Ayarlar> _ornek = new(() => new Ayarlar());` İlk erişimde, thread-safe olarak bir kez oluşturur.
- **`static readonly` alan:** .NET static başlatmayı bir kez ve thread-safe yapar; en kısa yol.

**Neden anti-pattern sayılır:** gizli bağımlılık (constructor'da görünmez), test etmesi zor (sahte verilemez, testler durumu paylaşır), kılık değiştirmiş global durum, somut sınıfa sıkı bağ (DIP ihlali).

**Modern .NET:** Pattern elle yazılmaz; `builder.Services.AddSingleton<IAyarlar, Ayarlar>()` ile tek örneği DI container yönetir. Sınıf normal bir sınıftır, bağımlılık constructor'da görünür, testte sahtesi verilebilir. Singleton nesne bütün istekler tarafından aynı anda kullanıldığı için içindeki değişen durum thread-safe olmalıdır; içine scoped servis (DbContext) alınmamalıdır (captive dependency).

### Singleton özet cevabı (5 madde)

Özetin doğru. Eksik kalan birkaç parçayı tamamlayınca mülakat için tam bir cevap olur:

1. **Nasıl yazılır?** `private` constructor (dışarıdan `new` yazılamasın) + tek nesneyi tutan `static` üye.
2. **Thread safety:** `if (_ornek == null)` kontrolü check-then-act olduğu için iki thread aynı anda gelirse iki nesne oluşabilir. Küçük bir düzeltme: Güvenliği sağlayan şey "lazy olması" değil, `Lazy<T>`'nin **içinde kilit kullanması**. Alternatifler de var: `static readonly` (eager, .NET thread-safe başlatır) ya da elle `lock` ile double-checked locking.
3. **Neden anti-pattern sayılır?** Bağımlılık gizli kalır (constructor'da görünmez) ve test etmek zorlaşır (sahte verilemez).
4. **Gerçek projede:** Elle yazmıyoruz, `AddSingleton` ile DI container'a bırakıyoruz.
5. **Dikkat edilecek nokta:** Singleton nesneyi bütün istekler aynı anda kullanır. İçinde değişen bir durum varsa thread-safe olmalı (sayaç örneğindeki `Interlocked`). Ayrıca içine `DbContext` gibi istek başına yaşayan bir servis alınmamalı (captive dependency, ASP.NET Core konusunda göreceğiz).

Bu beşini söyleyebiliyorsan Singleton sorusunu rahatça cevaplarsın.

## 10. parça: Factory

Singleton'daki gibi küçük adımlarla gideceğim.

### Adım 1: Sorun ne?

Bir uygulama kullanıcıya bildirim gönderiyor. Kullanıcı ayarlarından bildirim türünü seçiyor: SMS, e-posta ya da WhatsApp. Kodun farklı yerlerinde şöyle bir şey yazılmış:

```csharp
// Sipariş servisinde
IBildirimGonderici gonderici;
if (kullanici.Tercih == "Sms")
    gonderici = new SmsGonderici("api-key-123", "08501234567");
else if (kullanici.Tercih == "Email")
    gonderici = new EmailGonderici("smtp.firma.com", 587);
else
    gonderici = new WhatsAppGonderici("wa-token-xyz");

gonderici.Gonder(kullanici.Iletisim, "Siparişiniz alındı");
```

Aynı `if` bloğu kargo servisinde, iade servisinde, kampanya servisinde de var. Sorunlar:

- **Tekrar:** Nesneyi oluşturma kodu her yerde kopyalanmış.
- **Detaylar dağılmış:** API anahtarı, SMTP portu gibi oluşturma detayları her servisin içinde. SMTP portu değişirse dört yeri bulup değiştirmen gerekiyor.
- **Yeni tür eklemek zor:** Telegram gelirse dört yerdeki `if` bloğuna da ekleme yapman gerekiyor; birini unutursan hata.

Asıl dikkat çeken şey: Sipariş servisinin işi sipariş almak. Bildirim göndericinin **nasıl oluşturulacağını** (hangi anahtar, hangi port) bilmesi gerekmiyor. Sadece "bana bu kullanıcı için uygun bir gönderici ver" diyebilmeli.

### Günlük hayattan

Bir restorana gidip "bir pizza" diyorsun. Mutfağa girip hamuru kendin açmıyorsun, fırının ayarını bilmiyorsun. Sadece ne istediğini söylüyorsun, mutfak hazırlayıp önüne getiriyor. Mutfak bir **fabrika**: "neyi" istediğini sen söylüyorsun, "nasıl" yapılacağını o biliyor.

Factory pattern de tam bu: **Nesne oluşturma işini tek bir yerde toplamak.** İsteyen sadece neyi istediğini söyler; nasıl oluşturulacağını factory bilir.

### Adım 2: Factory'yi yazmak

Oluşturma işini tek bir sınıfa topluyoruz:

```csharp
public class BildirimGondericiFactory
{
    public IBildirimGonderici Olustur(string tur)
    {
        return tur switch
        {
            "Sms"      => new SmsGonderici("api-key-123", "08501234567"),
            "Email"    => new EmailGonderici("smtp.firma.com", 587),
            "WhatsApp" => new WhatsAppGonderici("wa-token-xyz"),
            _          => throw new NotSupportedException($"Bilinmeyen bildirim türü: {tur}")
        };
    }
}
```

`switch` ifadesi (C# 8+) az önceki `if / else if` zincirinin kısa yazılışı. `_` "hiçbiri değilse" demek.

Servisler artık şöyle:

```csharp
// Sipariş servisinde
var gonderici = _factory.Olustur(kullanici.Tercih);
gonderici.Gonder(kullanici.Iletisim, "Siparişiniz alındı");

// Kargo servisinde
var gonderici = _factory.Olustur(kullanici.Tercih);
gonderici.Gonder(kullanici.Iletisim, "Kargonuz yola çıktı");
```

Ne değişti?

| | Önce | Sonra |
| --- | --- | --- |
| Oluşturma kodu nerede? | Dört serviste kopyalanmış | Tek yerde: factory |
| SMTP portu değişirse | Dört yer değişir | Sadece factory değişir |
| Telegram gelirse | Dört `if` bloğuna ekleme | Factory'ye tek satır |
| Servis neyi biliyor? | Her göndericinin oluşturma detaylarını | Sadece "bana şu türde gönderici ver" demeyi |

Restoran benzetmesiyle: Servisler artık "bir SMS göndericisi" diye sipariş veriyor; mutfak (factory) hazırlayıp veriyor.

Factory'nin döndürdüğü şeyin tipine de dikkat: `IBildirimGonderici`. Servisler somut sınıfları (`SmsGonderici`) hiç görmüyor, sadece interface'i biliyor. Bu, SOLID'deki D'ye uygun.

Factory'yi gerçek projelerde kullanıyor muyuz? Evet, ama genelde elle yazılmış bir sınıf olarak değil.

### Elle yazılan factory sınıfları artık daha az

Modern ASP.NET Core'da **DI container'ın kendisi zaten büyük bir factory.** `builder.Services.AddScoped<IMailService, SmtpMailService>()` dediğinde "bu interface istenirse şu sınıfı oluştur" kuralını veriyorsun; oluşturma işini container yapıyor. Bu yüzden basit durumlarda ayrı bir factory sınıfı yazmaya gerek kalmıyor.

Bizim örnekteki gibi **"kullanıcının tercihine göre hangisi?"** sorusu için de .NET 8 ile gelen **keyed services** var. `switch`'li factory'yi büyük ölçüde gereksiz kılıyor:

```csharp
// Program.cs: her uygulamayı bir anahtarla kaydet
builder.Services.AddKeyedScoped<IBildirimGonderici, SmsGonderici>("Sms");
builder.Services.AddKeyedScoped<IBildirimGonderici, EmailGonderici>("Email");
builder.Services.AddKeyedScoped<IBildirimGonderici, WhatsAppGonderici>("WhatsApp");

// Kullanım: anahtarla iste
public class SiparisServisi(IServiceProvider sp)
{
    public void Tamamla(Kullanici k)
    {
        var gonderici = sp.GetRequiredKeyedService<IBildirimGonderici>(k.Tercih);
        gonderici.Gonder(k.Iletisim, "Siparişiniz alındı");
    }
}
```

Factory mantığı aynı (anahtar ver, nesne al), sadece işi container yapıyor. Öncesindeki .NET sürümlerinde aynı iş, OCP parçasında yaptığımız gibi `IEnumerable<IBildirimGonderici>` alıp içinden seçerek yapılıyordu.

### Ama "factory" kavramı her yerde

.NET'in kendisi factory'lerle dolu. Bunları muhtemelen zaten kullandın ya da kullanacaksın:

| Factory | Ne üretiyor? | Neden factory? |
| --- | --- | --- |
| `IHttpClientFactory` | `HttpClient` | Doğrudan `new HttpClient()` socket tükenmesine yol açıyordu (C# temellerinde gördük); factory bağlantıları havuzdan yönetiyor |
| `ILoggerFactory` | `ILogger` | Hangi kategoriye, nereye loglanacağını tek yerde ayarlamak |
| `IDbContextFactory<T>` | `DbContext` | Background service gibi DI scope'unun olmadığı yerlerde güvenle yeni DbContext oluşturmak (EF Core'da göreceğiz) |
| `WebApplication.CreateBuilder()` | Uygulamanın kendisi | Karmaşık kurulumu tek çağrıda toplamak |

### Kendin ne zaman yazarsın?

Nesneyi oluşturmak için **çalışma zamanında gelen bir bilgi** ve **biraz mantık** gerekiyorsa:

- Çok kiracılı (multi-tenant) bir sistemde, istek hangi müşteriye aitse ona özel ayarlarla bir istemci oluşturmak.
- Bir PDF, Excel ya da CSV rapor oluşturucusunu kullanıcının seçtiği formata göre, bazı ayarları da hesaplayarak kurmak.

Kısacası: **Basit "hangisi?" seçimini DI'a bırak; oluşturma işi gerçekten mantık içeriyorsa factory yaz.**

Mülakat için: "Factory, nesne oluşturma mantığını tek yerde toplar. ASP.NET Core'da DI container zaten bir factory görevi görüyor; çalışma zamanında seçim için keyed services ya da `IEnumerable` kullanırım. Framework'te `IHttpClientFactory` en bilinen örnek." Bu cevap hem kavramı hem de günümüz pratiğini bildiğini gösterir.

### 💡 Mülakat notu: Factory

Factory, nesne oluşturma işini tek bir yerde toplayan creational pattern'dir: isteyen ne istediğini söyler, nasıl oluşturulacağını factory bilir (restoran mutfağı). Oluşturma kodunun tekrarlanmasını önler, oluşturma detaylarını (anahtar, port) tek yerde tutar, yeni tür eklemeyi kolaylaştırır; döndürdüğü tip interface olduğu için kullanan taraf somut sınıfı tanımaz.

```csharp
public IBildirimGonderici Olustur(string tur) => tur switch
{
    "Sms"   => new SmsGonderici(...),
    "Email" => new EmailGonderici(...),
    _       => throw new NotSupportedException(tur)
};
```

Modern ASP.NET Core'da DI container zaten bir factory'dir; çalışma zamanında anahtara göre seçim için .NET 8 **keyed services** (`AddKeyedScoped`, `GetRequiredKeyedService`) ya da `IEnumerable<T>` kullanılır. Framework örnekleri: `IHttpClientFactory` (HttpClient'ı havuzdan yönetir, socket exhaustion'ı önler), `ILoggerFactory`, `IDbContextFactory<T>`. Elle factory, oluşturma gerçekten çalışma zamanı bilgisi ve mantık gerektirdiğinde yazılır (ör. kiracıya özel ayarlarla istemci kurmak).

## 11. parça: Strategy

**Aynı işi yapmanın birden fazla yolu varsa, her yolu ayrı bir sınıfa koymak ve hangisinin kullanılacağını çalışma zamanında seçebilmek.**

### Günlük hayattan

Telefondaki **navigasyon uygulaması**. Gideceğin yeri yazıyorsun, uygulama soruyor: "En hızlı rota mı, en kısa rota mı, ücretli yolsuz rota mı?"

- İş aynı: **A'dan B'ye rota hesaplamak.**
- Yöntem farklı: Her seçenek rotayı farklı bir mantıkla hesaplıyor.
- Seçimi sen yapıyorsun, üstelik yolculuğun ortasında bile değiştirebiliyorsun.

Uygulamanın geri kalanı (harita çizimi, sesli yönlendirme) hangi yöntemin seçildiğini bilmek zorunda değil. Sadece "bana rotayı ver" diyor.

Her rota hesaplama yöntemi bir **strateji**.

### Kodda

Bunu aslında OCP'de ödeme yöntemleriyle yazmıştık. Bu sefer navigasyon örneğiyle, pattern'in parçalarını adlandırarak:

```csharp
// 1. Strateji arayüzü: işin ne olduğu
public interface IRotaStratejisi
{
    Rota Hesapla(Konum baslangic, Konum hedef);
}

// 2. Somut stratejiler: işin farklı yapılış yolları
public class EnHizliRota : IRotaStratejisi
{
    public Rota Hesapla(Konum b, Konum h) { /* trafik verisiyle en kısa süre */ return new Rota(); }
}

public class EnKisaRota : IRotaStratejisi
{
    public Rota Hesapla(Konum b, Konum h) { /* en kısa mesafe */ return new Rota(); }
}

public class UcretsizRota : IRotaStratejisi
{
    public Rota Hesapla(Konum b, Konum h) { /* köprü/otoyol ücreti olmayan yollar */ return new Rota(); }
}

// 3. Bağlam (context): stratejiyi kullanan sınıf
public class Navigasyon
{
    private IRotaStratejisi _strateji;

    public Navigasyon(IRotaStratejisi strateji) => _strateji = strateji;

    public void StratejiDegistir(IRotaStratejisi yeni) => _strateji = yeni;   // çalışırken değiştir

    public void YolTarifiVer(Konum b, Konum h)
    {
        var rota = _strateji.Hesapla(b, h);   // hangi strateji takılıysa o çalışır
        Console.WriteLine($"Rota hazır: {rota}");
    }
}
```

Kullanımı:

```csharp
var nav = new Navigasyon(new EnHizliRota());
nav.YolTarifiVer(ev, is);              // en hızlı rota

nav.StratejiDegistir(new UcretsizRota());
nav.YolTarifiVer(ev, is);              // aynı nesne, şimdi ücretsiz rota
```

`Navigasyon` sınıfı değişmedi; sadece içine takılan strateji değişti. Composition parçasındaki araba ve motor örneğinin aynısı: araba (navigasyon) bir motora (stratejiye) **sahip**, motor değiştirilebiliyor.

Yeni bir yöntem ("manzaralı rota") eklemek için yeni bir sınıf yazıyorsun; `Navigasyon`'a dokunmuyorsun. OCP'nin uygulanma şekli tam olarak bu.

### Strategy ile Factory farkı

İkisi sık sık birlikte görüldüğü için karıştırılır:

| | Factory | Strategy |
| --- | --- | --- |
| Türü | Creational (oluşturma) | Behavioral (davranışsal) |
| Sorduğu soru | **Hangi nesneyi oluşturayım?** | **Bu işi hangi yolla yapayım?** |
| Odak | Nesnenin **doğuşu** | Nesnenin **davranışı** |
| Restoran benzetmesi | Mutfak: istediğin yemeği hazırlayıp verir | Pişirme yöntemi: ızgara mı, fırın mı, haşlama mı |

Gerçekte ikisi çoğunlukla **birlikte** çalışır: Factory, duruma göre doğru **stratejiyi oluşturur**; strateji de işi **yapar**.

```csharp
public class RotaStratejisiFactory
{
    public IRotaStratejisi Olustur(string tercih) => tercih switch
    {
        "Hizli"    => new EnHizliRota(),
        "Kisa"     => new EnKisaRota(),
        "Ucretsiz" => new UcretsizRota(),
        _          => new EnHizliRota()
    };
}

var strateji = factory.Olustur(kullanici.RotaTercihi);   // Factory: hangisini oluşturayım?
var nav = new Navigasyon(strateji);                       // Strategy: işi bu yolla yap
```

### Küçük stratejiler için: Func

Strateji tek bir metottan ibaretse, ayrı interface ve sınıflar yazmak yerine `Func` kullanılabilir. C# temellerinde gördüğümüz "davranışı parametre olarak vermek" fikri:

```csharp
Func<decimal, decimal> indirim = tutar => tutar * 0.9m;   // %10 indirim stratejisi
// Kampanyada: indirim = tutar => tutar > 500 ? tutar - 100 : tutar;

decimal odenecek = indirim(sepetToplami);
```

LINQ'teki `OrderBy(k => k.Tarih)` de aslında küçük bir strateji: sıralama algoritması aynı, "neye göre sıralanacağı" stratejisini sen veriyorsun. Strateji büyüdükçe, bağımlılıkları oldukça (veritabanı, API) interface + sınıf yapısına geçilir.

### 💡 Mülakat notu: Strategy

Strategy, aynı işin farklı yapılış yollarını ayrı sınıflara koyup hangisinin kullanılacağını çalışma zamanında seçmeyi sağlayan behavioral pattern'dir (navigasyonda en hızlı / en kısa / ücretsiz rota). Parçaları: strateji arayüzü (`IRotaStratejisi`), somut stratejiler (`EnHizliRota`, `UcretsizRota`) ve stratejiyi kullanan bağlam sınıfı (`Navigasyon`). Bağlam stratejiye composition ile sahiptir ve çalışırken değiştirebilir; yeni yöntem eklemek bağlamı değiştirmeyi gerektirmez (OCP'nin uygulanışı). `if` / `switch` zincirlerinin yerine kullanılır.

**Factory ile farkı:** Factory creational'dır, "hangi nesneyi oluşturayım?" sorusunu cevaplar. Strategy behavioral'dır, "bu işi hangi yolla yapayım?" sorusunu cevaplar. Sık sık birlikte kullanılır: factory doğru stratejiyi oluşturur, strateji işi yapar.

Tek metotluk küçük stratejiler `Func` ile ifade edilebilir (`Func<decimal, decimal> indirim`); LINQ'teki `OrderBy(k => k.Tarih)` de küçük bir stratejidir.

### 🧪 Alıştırma

Bir e-ticaret sitesinde kargo ücreti; Yurtiçi Kargo, Aras ve MNG için farklı hesaplanıyor. Kullanıcı sepette firmayı değiştirebiliyor ve ücret anında yeniden hesaplanıyor.

1. Burada strateji arayüzün ne olurdu?
2. Factory'ye de ihtiyacın var mı? Varsa neden?

<details>
<summary>Cevap</summary>

Strateji arayüzü her firmanın ücret hesaplamasını temsil eder; doğru hesaplayıcıyı seçmek için de factory gerekir. Mülakatta iyi duyulması için iki nokta:

**1. İsimlendirme:** `IKargo` yerine `IKargoUcretHesaplayici` gibi, interface'in **ne yaptığını** anlatan bir isim seç. `IKargo` dersen "kargonun kendisi" gibi anlaşılıyor; oysa bu interface bir kargoyu değil, kargo ücretini hesaplama **yöntemini** temsil ediyor. Bildirim örneğindeki `IMailService` / `IBildirimGonderici` meselesinin aynısı.

**2. Terim:** Interface'ler **inherit edilmez**, **implement edilir** (uygulanır). "AramasHesaplayici, `IKargoUcretHesaplayici`'yı implement ediyor" dersin. Inherit, bir sınıfın başka bir **sınıftan** türemesi için kullanılır. Kodda ikisi de `:` ile yazıldığı için karıştırılması çok normal, ama mülakatta doğru terimi kullanmak fark yaratır.

```csharp
public interface IKargoUcretHesaplayici
{
    decimal Hesapla(Sepet sepet);
}

public class YurticiHesaplayici : IKargoUcretHesaplayici { public decimal Hesapla(Sepet s) => /* ... */ 0; }
public class ArasHesaplayici    : IKargoUcretHesaplayici { public decimal Hesapla(Sepet s) => /* ... */ 0; }
public class MngHesaplayici     : IKargoUcretHesaplayici { public decimal Hesapla(Sepet s) => /* ... */ 0; }
```

Factory kısmında da haklısın: Elle yazacaksan bir `KargoHesaplayiciFactory` içinde `switch` ile oluşturursun. IoC ile yapacaksan, az önce gördüğümüz keyed services bu ihtiyacı karşılıyor:

```csharp
builder.Services.AddKeyedScoped<IKargoUcretHesaplayici, YurticiHesaplayici>("Yurtici");
builder.Services.AddKeyedScoped<IKargoUcretHesaplayici, ArasHesaplayici>("Aras");
builder.Services.AddKeyedScoped<IKargoUcretHesaplayici, MngHesaplayici>("Mng");

var hesaplayici = sp.GetRequiredKeyedService<IKargoUcretHesaplayici>(sepet.SeciliFirma);
var ucret = hesaplayici.Hesapla(sepet);
```

Kullanıcı firmayı değiştirince sadece anahtar değişiyor, ücret yeniden hesaplanıyor. Burada **Strategy** (her firmanın kendi hesaplaması) ve **Factory** (doğru hesaplayıcıyı anahtara göre vermek, burada DI container'ın yaptığı iş) birlikte çalışıyor.

</details>

### Ek: Keyed services: ne zaman AddKeyedScoped?

Hayır, normalde kullandığın **`AddScoped`** (ya da `AddSingleton`, `AddTransient`). Hatırlamaman çok normal; keyed services hem yeni hem de sadece belirli bir durumda kullanılıyor.

**Normal durum: bir interface, bir uygulama**

Projelerin büyük çoğunluğu böyle:

```csharp
builder.Services.AddScoped<IKargoRepository, KargoRepository>();
builder.Services.AddScoped<IMailService, SmtpMailService>();
```

`IMailService` istenince her zaman `SmtpMailService` geliyor. Seçim yapacak bir şey yok, keyed'a gerek yok.

**Özel durum: bir interface, birden fazla uygulama, çalışırken seçim**

Kargo firmaları gibi aynı interface'in birden fazla uygulaması olup çalışma zamanında birinin seçilmesi gerektiğinde ihtiyaç doğuyor. Bunun yaygın üç yolu var:

1. **`IEnumerable<T>` ile hepsini alıp içinden seçmek.** En yaygın ve en eski yöntem; OCP'de ödeme yöntemlerinde böyle yaptık. Her .NET sürümünde çalışır, var olan projelerde en çok bunu görürsün.

   ```csharp
   builder.Services.AddScoped<IKargoUcretHesaplayici, ArasHesaplayici>();
   builder.Services.AddScoped<IKargoUcretHesaplayici, MngHesaplayici>();

   public class SepetServisi(IEnumerable<IKargoUcretHesaplayici> hesaplayicilar) { /* Firma adına göre seç */ }
   ```

2. **Elle yazılmış bir factory.** `switch` ile seçen bir sınıf; 10. parçada yazdığımız gibi.

3. **Keyed services (`AddKeyedScoped`).** .NET 8 ile, Kasım 2023'te geldi. Yeni projelerde giderek yaygınlaşıyor, ama daha eski kod tabanlarında pek göremezsin.

Mülakatta "aynı interface'in birden fazla uygulaması varsa DI'da nasıl seçersin?" diye sorulursa, `IEnumerable<T>` ile seçmeyi ve .NET 8 sonrası keyed services'i söylemen yeterli.

## 12. parça: Decorator

**Bir nesnenin sınıfını değiştirmeden, onu "sarmalayarak" ona yeni davranış eklemek.**

### Günlük hayattan

Bir kafede kahve sipariş ediyorsun:

- Sade filtre kahve: 50 TL
- **Süt ekle:** +10 TL
- **Karamel şurubu ekle:** +15 TL
- **Ekstra shot ekle:** +20 TL

Her ekleme, kahvenin **üstüne** bir şey koyuyor. Kahvenin kendisi değişmiyor; ekstralar onu sarıyor. Sırayla da ekleyebiliyorsun, istediğin kombinasyonla da: sütlü, karamelli, sütlü + karamelli + shot...

Bunu kalıtımla yapmaya çalışsaydın composition parçasındaki sınıf patlamasını yaşardın: `SutluKahve`, `KaramelliKahve`, `SutluKaramelliKahve`, `SutluKaramelliShotluKahve`...

Decorator'da ise her ekstra, bir kahveyi alıp onu **saran** küçük bir parça oluyor.

### Kodda: önce kahve

```csharp
public interface IKahve
{
    decimal Fiyat();
    string Aciklama();
}

public class FiltreKahve : IKahve
{
    public decimal Fiyat() => 50m;
    public string Aciklama() => "Filtre kahve";
}

// Decorator: kendisi de bir IKahve, içinde de bir IKahve tutuyor
public class Sut : IKahve
{
    private readonly IKahve _kahve;                     // sarılan kahve
    public Sut(IKahve kahve) => _kahve = kahve;

    public decimal Fiyat() => _kahve.Fiyat() + 10m;     // içindekinin fiyatına ekle
    public string Aciklama() => _kahve.Aciklama() + ", süt";
}

public class Karamel : IKahve
{
    private readonly IKahve _kahve;
    public Karamel(IKahve kahve) => _kahve = kahve;

    public decimal Fiyat() => _kahve.Fiyat() + 15m;
    public string Aciklama() => _kahve.Aciklama() + ", karamel";
}
```

Kullanımı:

```csharp
IKahve kahve = new FiltreKahve();       // 50
kahve = new Sut(kahve);                  // 60
kahve = new Karamel(kahve);              // 75

Console.WriteLine($"{kahve.Aciklama()}: {kahve.Fiyat()} TL");
// Filtre kahve, süt, karamel: 75 TL
```

`kahve.Fiyat()` çağrılınca adım adım ne oluyor:

1. `Karamel.Fiyat()` çalışıyor → "içimdekinin fiyatı + 15" diyor → içindeki `Sut`'a soruyor.
2. `Sut.Fiyat()` çalışıyor → "içimdekinin fiyatı + 10" diyor → içindeki `FiltreKahve`'ye soruyor.
3. `FiltreKahve.Fiyat()` → 50 döndürüyor.
4. Geri dönerken: 50 + 10 = 60, 60 + 15 = **75**.

Bir **Matruşka bebeği** gibi: her katman içindekini sarıyor ve işin bir parçasını ona devrediyor.

Decorator'ın iki kuralı:

1. **Sardığı şeyle aynı interface'i uygular** (`Sut : IKahve`). Bu sayede dışarıdan bakan biri sarılmış kahve ile sade kahveyi ayırt edemez; ikisi de `IKahve`.
2. **İçinde sardığı nesneyi tutar** ve işi ona devreder, öncesine ya da sonrasına kendi ekini koyar.

### Backend'de asıl kullanım: cache ve loglama eklemek

Kahve örneği konuyu anlamak için. Gerçek projede Decorator en çok, **var olan bir servise dokunmadan** loglama, cache, retry gibi "yan" davranışlar eklemek için kullanılır.

Bir ürün servisin var ve veritabanından okuyor:

```csharp
public interface IUrunServisi
{
    Task<Urun?> GetirAsync(int id);
}

public class UrunServisi(AppDbContext db) : IUrunServisi
{
    public Task<Urun?> GetirAsync(int id) => db.Urunler.FindAsync(id).AsTask();
}
```

Ürünler çok sık okunuyor ve cache eklemek istiyorsun. `UrunServisi`'nin içine cache kodu yazmak yerine onu bir **cache decorator** ile sarıyorsun:

```csharp
public class CacheliUrunServisi(IUrunServisi ic, IMemoryCache cache) : IUrunServisi
{
    public async Task<Urun?> GetirAsync(int id)
    {
        if (cache.TryGetValue($"urun:{id}", out Urun? urun))
            return urun;                                 // cache'te varsa veritabanına hiç gitme

        urun = await ic.GetirAsync(id);                 // yoksa asıl servise sor
        cache.Set($"urun:{id}", urun, TimeSpan.FromMinutes(5));
        return urun;
    }
}
```

Loglama da ayrı bir katman:

```csharp
public class LogluUrunServisi(IUrunServisi ic, ILogger<LogluUrunServisi> logger) : IUrunServisi
{
    public async Task<Urun?> GetirAsync(int id)
    {
        var sure = Stopwatch.StartNew();
        var urun = await ic.GetirAsync(id);
        logger.LogInformation("Ürün {Id} {Ms} ms'de getirildi", id, sure.ElapsedMilliseconds);
        return urun;
    }
}
```

Katmanlar: `Loglu → Cacheli → UrunServisi`. Her biri tek bir iş yapıyor:

- `UrunServisi` sadece veritabanından okuyor (SRP).
- Cache'i kaldırmak istersen sadece sarmayı kaldırıyorsun; `UrunServisi`'ne hiç dokunmuyorsun (OCP).
- Kullanan kod hâlâ sadece `IUrunServisi`'ni biliyor; arkada kaç katman olduğundan habersiz.

DI'a kaydetmek için ya katmanları elle bağlarsın ya da yaygın kullanılan **Scrutor** kütüphanesinin `Decorate` metodunu kullanırsın:

```csharp
builder.Services.AddScoped<IUrunServisi, UrunServisi>();
builder.Services.Decorate<IUrunServisi, CacheliUrunServisi>();   // Scrutor
builder.Services.Decorate<IUrunServisi, LogluUrunServisi>();
```

### Aynı fikri başka yerlerde de göreceksin

Decorator'ın "bir şeyi sar, öncesine ve sonrasına ekle, işi içeriye devret" fikri .NET'te çok yerde var:

- **ASP.NET Core middleware:** Her middleware bir sonrakini sarıyor; isteği içeri iletiyor, dönüşte cevaba bir şey ekliyor (3. konu).
- **MediatR pipeline behavior:** Her handler'ın etrafına validation, loglama, transaction sarmak (10. konu).
- **`HttpClient`'ın `DelegatingHandler`'ı:** Her HTTP isteğinin etrafına retry, token ekleme, loglama koymak.

### 💡 Mülakat notu: Decorator

Decorator, bir nesnenin sınıfını değiştirmeden onu sarmalayarak yeni davranış ekleyen structural pattern'dir. Decorator sardığı nesneyle **aynı interface'i uygular** ve içinde o nesneyi tutar; işi ona devreder, öncesine ya da sonrasına kendi ekini koyar. Katmanlar iç içe sarılabilir (kahveye süt, karamel eklemek; Matruşka).

Kalıtımla her kombinasyon için ayrı sınıf yazmak gerekirdi; Decorator'da ekler serbestçe birleştirilir. Backend'de en sık kullanımı, var olan bir servise dokunmadan cache, loglama, retry gibi yan davranışlar eklemektir:

```csharp
public class CacheliUrunServisi(IUrunServisi ic, IMemoryCache cache) : IUrunServisi
{
    public async Task<Urun?> GetirAsync(int id)
    {
        if (cache.TryGetValue($"urun:{id}", out Urun? urun)) return urun;
        urun = await ic.GetirAsync(id);
        cache.Set($"urun:{id}", urun, TimeSpan.FromMinutes(5));
        return urun;
    }
}
```

Asıl servis tek işini yapar (SRP), ekler mevcut kodu değiştirmeden takılıp çıkarılır (OCP), kullanan kod sadece interface'i bilir. DI kaydı elle ya da Scrutor'ın `Decorate` metoduyla yapılır. Aynı fikir ASP.NET Core middleware'inde, MediatR pipeline behavior'larında ve `HttpClient`'ın `DelegatingHandler`'ında da vardır.

### Ek: Tek çağrıda bütün zincir nasıl çalışıyor?

Tek birini çağırıyorsun; **hepsi zincir halinde kendiliğinden çalışıyor.** Ayrı ayrı çağırmıyorsun. Bunun nasıl olduğunu, DI'ın arkada ne yaptığını göstererek anlatayım.

##### DI arkada ne oluşturuyor?

Şu kaydı yaptın:

```csharp
builder.Services.AddScoped<IUrunServisi, UrunServisi>();
builder.Services.Decorate<IUrunServisi, CacheliUrunServisi>();
builder.Services.Decorate<IUrunServisi, LogluUrunServisi>();
```

Controller `IUrunServisi` istediğinde DI container, kabaca **senin yerine şu kodu yazıp çalıştırıyor**:

```csharp
var enIcteki  = new UrunServisi(db);                       // asıl iş: veritabanından okur
var ortadaki  = new CacheliUrunServisi(enIcteki, cache);   // içine asıl servisi koydu
var enDistaki = new LogluUrunServisi(ortadaki, logger);    // içine cache'li olanı koydu

IUrunServisi verilen = enDistaki;                          // controller'a EN DIŞTAKİ verilir
```

Controller eline **tek bir nesne** alıyor: `LogluUrunServisi`. Ama o nesnenin içinde `CacheliUrunServisi` var, onun içinde de `UrunServisi`. Kutunun içinde kutu, onun içinde bir kutu daha.

Controller bundan habersiz; ona göre elindeki sadece bir `IUrunServisi`:

```csharp
public class UrunController(IUrunServisi urunServisi) : ControllerBase
{
    [HttpGet("{id}")]
    public Task<Urun?> Get(int id) => urunServisi.GetirAsync(id);   // TEK çağrı
}
```

##### O tek çağrı yapılınca ne oluyor?

Her katmana bir `Console.WriteLine` koyduğumuzu düşün. Controller `urunServisi.GetirAsync(5)` diyor:

**İlk istek (cache boş):**

```
1. LogluUrunServisi.GetirAsync(5)     → "Süreyi başlat", içindekine (Cacheli) sor
2.   CacheliUrunServisi.GetirAsync(5) → "Cache'te var mı? Yok", içindekine (asıl servis) sor
3.     UrunServisi.GetirAsync(5)      → veritabanına gider, ürünü getirir
4.   CacheliUrunServisi               → ürünü cache'e koyar, yukarı döndürür
5. LogluUrunServisi                   → "Ürün 5, 120 ms'de getirildi" diye loglar, controller'a döndürür
```

**İkinci istek (aynı ürün, cache dolu):**

```
1. LogluUrunServisi.GetirAsync(5)     → "Süreyi başlat", içindekine (Cacheli) sor
2.   CacheliUrunServisi.GetirAsync(5) → "Cache'te var mı? VAR", hemen döndürür
                                        (UrunServisi'ne hiç sorulmadı, veritabanına gidilmedi)
3. LogluUrunServisi                   → "Ürün 5, 1 ms'de getirildi" diye loglar, döndürür
```

Controller iki seferde de aynı tek satırı çağırdı. Hangi katmanın çalışıp hangisinin atlanacağına zincirin kendisi karar verdi.

##### Bağlantıyı sağlayan satır

Her decorator'ın içinde şu satır var:

```csharp
urun = await ic.GetirAsync(id);   // "ic" = içimde sardığım nesne
```

Zinciri çalıştıran şey bu. Her katman işini yapıp **içindekini çağırıyor**; içindeki de aynısını yapıyor. Kahve örneğinde `_kahve.Fiyat() + 10` satırı neyse, burada da `ic.GetirAsync(id)` o.

##### Daha önce kullanmamış olman normal

Decorator'ı elle yazmak, DI kaydı da biraz ek iş gerektirdiği için her projede görmezsin. Ama aynı mekanizmayı farkında olmadan kullanıyorsun:

- **ASP.NET Core middleware:** `app.UseAuthentication(); app.UseAuthorization();` dediğinde her middleware bir sonrakini sarıyor; bir istek hepsinden sırayla geçiyor. Sen tek tek çağırmıyorsun.
- **MediatR pipeline behavior:** Validation behavior'ı eklediysen, `mediator.Send(...)` tek çağrısında önce validation, sonra handler çalışıyor.

İkisi de "en dıştakini çağır, zincir kendisi içeri doğru ilerlesin" mantığı.

### 🧪 Alıştırma

Bir `IOdemeServisi` var ve ödeme API'si bazen geçici hatalar veriyor. Ödeme servisinin koduna dokunmadan, hata olunca **3 kez tekrar deneyen** bir yapı kurmak istiyorsun. Decorator ile bunu nasıl kurgularsın? (Kodun tamamını yazmana gerek yok, sınıfın adını ve içinde ne yapacağını anlatman yeterli.)

<details>
<summary>Cevap</summary>

Akla ilk gelebilecek kuyruk çözümü de geçerli, ama farklı bir durum için. Kuyruk + retry + DLQ (dead letter queue) yaklaşımı, iş **arka planda** yapılıyorsa doğru: Ödeme isteği kuyruğa atılır, worker işler, olmazsa birkaç kez tekrar dener, yine olmazsa DLQ'ya gönderir. RabbitMQ konusunda tam olarak bunu göreceğiz.

Soruda ise kullanıcı ödeme butonuna basmış ve **cevabı bekliyor**. Burada aynı isteğin içinde, birkaç kez denemek gerekiyor. Decorator ile şöyle olur:

```csharp
public class RetryliOdemeServisi(IOdemeServisi ic, ILogger<RetryliOdemeServisi> logger) : IOdemeServisi
{
    public async Task<OdemeSonucu> OdemeAlAsync(OdemeIstegi istek)
    {
        for (int deneme = 1; deneme <= 3; deneme++)
        {
            try
            {
                return await ic.OdemeAlAsync(istek);   // asıl servise sor
            }
            catch (HttpRequestException ex) when (deneme < 3)
            {
                logger.LogWarning(ex, "Ödeme denemesi {Deneme} başarısız, tekrar denenecek", deneme);
                await Task.Delay(TimeSpan.FromSeconds(deneme));   // 1 sn, 2 sn bekle
            }
        }
        throw new UnreachableException();   // derleyici için; 3. denemede hata zaten yukarı fırlar
    }
}
```

Önceki örneklerle aynı yapı:

- `IOdemeServisi`'ni **uyguluyor**, içinde bir `IOdemeServisi` **tutuyor**.
- İşi içindekine **devrediyor**, etrafına tekrar deneme mantığını **sarıyor**.
- Asıl `OdemeServisi`'nin kodu hiç değişmedi.

İki önemli not, ikisi de mülakatta seni öne çıkarır:

**1. Ödemede dikkat: idempotency.** İlk deneme aslında başarılı olmuş ama cevap yolda kaybolmuş olabilir. Tekrar denersen müşteriden **iki kez** para çekebilirsin. Bu yüzden ödeme gibi işlemlerde her isteğe bir **idempotency key** (benzersiz istek numarası) eklenir; ödeme sağlayıcısı aynı anahtarla gelen ikinci isteği yeni ödeme olarak işlemez. Kuyruk yaklaşımında da aynı kural geçerli. 20. konuda (dağıtık sistem desenleri) detaylı göreceğiz.

**2. Gerçekte bunu elle yazmıyoruz.** .NET'te bu iş için **Polly** kütüphanesi ve onun üzerine kurulu `Microsoft.Extensions.Http.Resilience` paketi var. Retry, artan bekleme süresi (exponential backoff), circuit breaker gibi politikaları hazır veriyor. Örneğin bir `HttpClient`'a:

```csharp
builder.Services.AddHttpClient<OdemeApiClient>()
    .AddStandardResilienceHandler();   // retry, timeout, circuit breaker hazır
```

Bu da arkada az önce konuştuğumuz `DelegatingHandler` ile, yani Decorator mantığıyla çalışıyor.

Mülakat için özet: **"Kullanıcı cevabı bekliyorsa retry'ı isteğin içinde, decorator ya da Polly ile yaparım. İş arka planda yapılabiliyorsa kuyruk, retry ve DLQ kullanırım. Her iki durumda da idempotency'ye dikkat ederim."**

</details>

## 13. parça: Repository ve Unit of Work

İki ayrı pattern, ama neredeyse hep birlikte anılırlar. Önce Repository, sonra Unit of Work, en sonda da EF Core ile ilişkilerine bakacağız.

### Adım 1: Repository nedir?

**Veriye erişim kodunu (veritabanı sorguları) iş kurallarından ayırıp tek bir yerde toplamak; iş kodunun verilere sanki bellekteki bir koleksiyonmuş gibi erişmesini sağlamak.**

#### Günlük hayattan

Bir **kütüphane** düşün. Bir kitap istediğinde depoya girip rafları kendin karıştırmıyorsun. Görevliye "Suç ve Ceza'yı istiyorum" diyorsun, o getiriyor. Kitabı iade ederken de görevliye veriyorsun, nereye konacağını o biliyor.

- Kitabın hangi katta, hangi rafta durduğunu bilmek zorunda değilsin.
- Kütüphane depoyu yeniden düzenlese, kitapları başka binaya taşısa bile sen yine aynı şekilde görevliye soruyorsun.

Görevli bir **repository**. Sen "ne istediğini" söylüyorsun, "nereden ve nasıl getirileceğini" o biliyor.

#### Kodda: önce sorun

```csharp
public class SiparisServisi
{
    public void SiparisVer(int musteriId, List<Urun> urunler)
    {
        // İş kuralının ortasında SQL
        using var baglanti = new SqlConnection("Server=...");
        baglanti.Open();
        var musteri = baglanti.QuerySingle<Musteri>("SELECT * FROM Musteriler WHERE Id = @id", new { id = musteriId });

        if (musteri.KaraListede)
            throw new InvalidOperationException("Müşteri sipariş veremez");

        baglanti.Execute("INSERT INTO Siparisler (...) VALUES (...)", /* ... */);
    }
}
```

İş kuralı ("kara listedeki müşteri sipariş veremez") ile SQL kodu iç içe geçmiş. Sorunlar tanıdık:

- **SRP ihlali:** Sınıfın hem iş kuralı hem de veritabanı yüzünden değişmesi gerekiyor.
- **DIP ihlali:** İş kuralı doğrudan SQL Server'a bağlı.
- **Test edilemiyor:** "Kara listedeki müşteri sipariş veremez" kuralını test etmek için gerçek bir veritabanı lazım.
- **Tekrar:** "Müşteriyi Id ile getir" sorgusu başka servislerde de kopyalanmış.

#### Repository ile

```csharp
// İş kodunun ihtiyacını anlatan arayüz: SQL yok, sadece "ne istiyorum"
public interface IMusteriRepository
{
    Task<Musteri?> GetirAsync(int id);
}

public interface ISiparisRepository
{
    Task EkleAsync(Siparis siparis);
}

// Veri erişim detayları burada (Infrastructure katmanında)
public class SqlMusteriRepository(AppDbContext db) : IMusteriRepository
{
    public Task<Musteri?> GetirAsync(int id) => db.Musteriler.FindAsync(id).AsTask();
}

// İş kodu artık sadece arayüzleri biliyor
public class SiparisServisi(IMusteriRepository musteriler, ISiparisRepository siparisler)
{
    public async Task SiparisVerAsync(int musteriId, List<Urun> urunler)
    {
        var musteri = await musteriler.GetirAsync(musteriId)
            ?? throw new InvalidOperationException("Müşteri bulunamadı");

        if (musteri.KaraListede)
            throw new InvalidOperationException("Müşteri sipariş veremez");

        await siparisler.EkleAsync(new Siparis(musteri, urunler));
    }
}
```

Kütüphane benzetmesiyle: `SiparisServisi` artık depoya girmiyor, görevliye (repository'ye) soruyor.

Kazandıklarımız:

- İş kuralı ile veri erişimi ayrıldı (SRP).
- İş kodu soyutlamaya bağlı (DIP). Veritabanı değişse bile `SiparisServisi` değişmiyor.
- Testte sahte bir `IMusteriRepository` verip "kara listedeki müşteri" kuralını veritabanı olmadan test edebiliyorsun.
- "Müşteriyi Id ile getir" tek bir yerde.

Bunun neredeyse tamamı SOLID'in S ve D'sinin bir uygulaması. Repository'nin yeni bir fikir getirmediğini, öğrendiklerimizi veri erişimine uyguladığını görüyorsun.

### Adım 2: Unit of Work nedir?

**Bir iş sırasında yapılan bütün değişiklikleri toplayıp tek seferde kaydetmek: ya hepsi kaydedilir ya hiçbiri.**

#### Önce sorun

Sipariş verilirken iki şey olmalı:
1. Sipariş kaydedilir.
2. Ürünün stoğu düşülür.

Her repository kendi kaydını kendisi yaparsa:

```csharp
public async Task SiparisVerAsync(Siparis siparis)
{
    await siparisRepo.EkleAsync(siparis);         // içeride SaveChanges → veritabanına yazıldı
    await stokRepo.DusAsync(siparis.UrunId, 1);   // içeride SaveChanges → burada hata çıktı!
}
```

Sipariş veritabanına yazıldı ama stok düşülmedi. Veri **yarım kaldı**, yani tutarsız. Elinde stokta olmayan bir ürünün siparişi var.

Repository tek başına bunu çözemez, çünkü her repository yalnızca kendi tablosunu biliyor. "Bu iki işlem birlikte olmalı" bilgisi hiçbir repository'de yok.

#### Günlük hayattan

**Market alışverişi** düşün. Sepete süt, ekmek, yumurta koyuyorsun. Her ürünü rafından alırken parasını ödemiyorsun; hepsini **kasada tek seferde** ödüyorsun.

- Kartın kasada reddedilirse hiçbir ürünü almamış oluyorsun. "Sütü aldım ama ekmeği alamadım" gibi yarım bir durum olmuyor.
- Sepet = Unit of Work. Rafa gidip ürün almak = repository işlemleri. Kasada ödemek = `SaveChanges`.

Bankadaki **havale** de aynı: senin hesabından para düşüp karşı hesaba geçmezse kabul edilemez. İkisi birlikte olmalı ya da hiç olmamalı.

#### Kodda

```csharp
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

// Repository'ler artık kendileri kaydetmiyor, sadece "sepete koyuyor"
public class SiparisRepository(AppDbContext db) : ISiparisRepository
{
    public void Ekle(Siparis siparis) => db.Siparisler.Add(siparis); // SaveChanges YOK
}

public class StokRepository(AppDbContext db) : IStokRepository
{
    public async Task DusAsync(int urunId, int adet)
    {
        var stok = await db.Stoklar.FirstAsync(s => s.UrunId == urunId);
        stok.Adet -= adet; // sadece bellekte değişti, SaveChanges YOK
    }
}

// UnitOfWork aynı DbContext'i paylaşır ve kasa görevi görür
public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}

// Servis
public class SiparisServisi(ISiparisRepository siparisler, IStokRepository stoklar, IUnitOfWork uow)
{
    public async Task SiparisVerAsync(Siparis siparis)
    {
        siparisler.Ekle(siparis);                    // sepete koy
        await stoklar.DusAsync(siparis.UrunId, 1);   // sepete koy
        await uow.SaveChangesAsync();                // kasada tek seferde öde
    }
}
```

#### Arka planda ne oluyor?

- Üç sınıf da (`SiparisRepository`, `StokRepository`, `UnitOfWork`) **aynı `AppDbContext` örneğini** alıyor. Bu yüzden DbContext'i `AddDbContext` ile Scoped kaydediyoruz: bir HTTP isteği boyunca herkes aynı DbContext'i görüyor. Hepsi aynı sepete ürün koyuyor yani.
- `db.Siparisler.Add(...)` ve `stok.Adet -= 1` veritabanına gitmez. DbContext'in **Change Tracker**'ı bu değişiklikleri bellekte not eder.
- `SaveChangesAsync()` çağrılınca EF Core tüm değişiklikleri **tek bir transaction** içinde gönderir: `INSERT Siparisler` + `UPDATE Stoklar`. Biri hata verirse transaction geri alınır (rollback) ve hiçbiri kalıcı olmaz.

Özet: **Repository "neyi" kaydedeceğini bilir, Unit of Work "ne zaman ve hep birlikte" kaydedileceğine karar verir.**

#### SaveChanges unutulursa?

Hiçbir şey yazılmaz. Dikkat edilmesi gereken bir nokta var: **hata da almazsın.** İstek biter, Scoped DbContext dispose edilir, Change Tracker'daki değişiklikler bellekle birlikte sessizce kaybolur. Sepeti kasaya götürmeden marketten çıkmak gibi düşün: kimse bağırmaz, sadece eve eli boş gelirsin. Bu yüzden "kayıt neden oluşmadı" hatalarında ilk bakılacak yer, `SaveChanges`'in çağrılıp çağrılmadığıdır.

### Adım 3: EF Core ile ilişkisi (mülakatta en çok tartışılan kısım)

Asıl ilginç nokta şu: **EF Core zaten bu iki pattern'i içeride uyguluyor.**

| Pattern | EF Core'daki karşılığı |
|---|---|
| Repository | `DbSet<T>`: Add, Remove, Find, sorgular |
| Unit of Work | `DbContext`: Change Tracker + `SaveChanges` tek transaction |

Microsoft'un kendi dokümanı da bunu böyle söylüyor. O zaman soru şu: **EF Core'un üstüne bir de kendi Repository/UoW katmanımızı yazmalı mıyız?**

#### Generic repository tartışması

Çok görülen bir kalıp var:

```csharp
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id);
    Task<List<T>> GetAllAsync();
    void Add(T entity);
    void Update(T entity);
    void Delete(T entity);
}
```

Günlük hayattan düşünürsek: kütüphanede zaten bir görevli var (DbSet). Sen o görevlinin önüne ikinci bir görevli koyuyorsun. Bu ikinci görevli de yalnızca "kitap getir, kitap al" diyebiliyor ve ilk görevlinin bildiği özel işleri (Include, AsNoTracking, projeksiyon gibi) bilmiyor.

**Eleştiriler:**
- DbSet'i sadece yeniden sarmalıyor. Ekstra kod var ama ekstra değer yok.
- EF'in güçlü özellikleri kayboluyor: `Include`, `AsNoTracking`, `Select` ile projeksiyon. `GetAllAsync()` bütün tabloyu belleğe çeker.
- Bunu çözmek için `IQueryable<T>` döndürürsen bu sefer soyutlama sızar: EF sorguları yine servise taşınır, repository'nin anlamı kalmaz.

**Savunanlar ne der:**
- Bütün entity'lerde tutarlı bir API olur.
- İş katmanı EF'e doğrudan bağlı olmaz (DIP).
- Testte kolayca mock'lanır. (Karşı argüman: EF Core'da InMemory/SQLite veya Testcontainers ile gerçeğe yakın test yapılabiliyor.)
- ABP gibi framework'ler generic repository ile geliyor, yani gerçek projelerde karşına çıkacak.

#### Ne zaman repository yazmak mantıklı?

Genel değil, **ihtiyaca özel** repository'ler daha çok kabul görüyor:

```csharp
public interface ISiparisRepository
{
    Task<Siparis?> KalemleriyleGetirAsync(int id);       // Include burada saklı
    Task<List<Siparis>> BekleyenleriGetirAsync(DateTime once);
    void Ekle(Siparis siparis);
}
```

- **DDD'de** her aggregate için bir repository yazılır (Sipariş + kalemleri birlikte yüklenir ve kaydedilir).
- Karmaşık sorgular tek bir yerde toplanmış olur, birçok serviste kopyalanmaz.
- Veri birden fazla kaynaktan geliyorsa (EF + Dapper + harici API) arayüz gerçekten bir şeyi saklar.

Küçük ve orta projelerde, özellikle CQRS kullanırken, birçok ekip handler içinde **doğrudan DbContext** kullanıyor.

#### Mülakatta nasıl cevaplarsın?

> "EF Core'da DbSet zaten repository, DbContext zaten unit of work. Generic repository çoğu zaman gereksiz bir katman, çünkü EF'in özelliklerini kısıtlıyor. Ama aggregate'e özel, anlamlı metotları olan repository'ler sorguları tek yerde toplamak ve iş katmanını EF'den ayırmak için faydalı. Hangisinin seçileceği projeye ve ekibin kurallarına bağlı."

Bu cevap "iki tarafı da biliyorum ve bir gerekçeyle seçiyorum" mesajı verir. Mülakatçının duymak istediği de budur.

Bonus: Birden fazla `SaveChanges` çağrısını aynı transaction'da toplaman gerekirse (ya da Dapper ile EF'i birlikte kullanırsan) `await db.Database.BeginTransactionAsync()` ile transaction'ı elle açıp en sonda `CommitAsync()` çağırırsın.

#### Generic GetAllAsync tuzağı: neden List<T> tehlikeli?

**Yan nokta (değiştirilebilirlik):** `List<T>` dönersen çağıran taraf `Add`/`Remove` yapabilir. Bunu engellemek için `IReadOnlyList<T>` veya `IReadOnlyCollection<T>` döndürmek iyi bir pratik. Ama bu bir **tasarım** meselesi. Ayrıca o listeye eleman eklemek veritabanını zaten etkilemez, sadece bellekteki listeyi değiştirir.

**Asıl sorun (performans):** `List<T>` döndürmek, **sorgunun o anda çalışıp bütün tablonun belleğe çekilmesi** demek.

```csharp
// Repository içi
public Task<List<Siparis>> GetAllAsync() => db.Siparisler.ToListAsync();

// Servis
var sonOn = (await repo.GetAllAsync())
    .Where(s => s.Durum == "Bekliyor")
    .OrderByDescending(s => s.Tarih)
    .Take(10);
```

Arka planda olanlar:
1. `ToListAsync()` → `SELECT * FROM Siparisler`. Tabloda 1 milyon satır varsa **1 milyon satır** ağdan gelir, 1 milyon nesne oluşturulur ve Change Tracker hepsini izler.
2. `Where`/`OrderBy`/`Take` artık `IQueryable` üzerinde değil, `List` üzerinde çalışır, yani **LINQ to Objects**. Filtre SQL'e gitmez, C# tarafında bellekte yapılır.
3. Sonuçta 10 satıra ihtiyacın vardı ama 1 milyon satır çektin.

Doğrusu, filtrenin SQL'e gitmesi:

```sql
SELECT TOP 10 * FROM Siparisler WHERE Durum = 'Bekliyor' ORDER BY Tarih DESC
```

Bu C# konusundaki **IEnumerable vs IQueryable** farkının ta kendisi. `IQueryable` ifadeyi biriktirip SQL'e çevirir, `List` ise "veri geldi, gerisini bellekte hallederim" der.

Bu yüzden generic repository'deki `GetAllAsync()` sinsi bir tuzak. Çözüm ya ihtiyaca özel metot yazmak (`BekleyenleriGetirAsync(int adet)`) ya da `IQueryable` döndürmek; o da az önce konuştuğumuz soyutlama sızıntısı sorununu getiriyor.

Mülakatta tek cümleyle: **"List dönen GetAll bütün tabloyu belleğe çeker; sonradan yazılan filtreler SQL'de değil bellekte çalışır."**

---

## Tekrar için tek sayfalık özet

| Konu | Tek cümlede | Akılda kalsın diye |
| --- | --- | --- |
| Encapsulation | Veriyi gizle, değişikliği kuralı koruyan metotlardan yaptır | `Bakiye { get; private set; }` + `ParaCek()` |
| Inheritance | "Bir türüdür" ilişkisi, kodu üst sınıftan miras almak | Koli bir Gönderidir |
| Polymorphism | Aynı çağrı, nesnenin gerçek tipine göre farklı çalışır | `odeme.OdemeAl()` |
| Abstraction | Ne yaptığını göster, nasıl yaptığını gizle | Arabanın direksiyonu |
| Overload / Override | Overload: aynı isim, farklı parametre (derleme zamanı). Override: alt sınıf metodu değiştirir (çalışma zamanı) | |
| abstract / virtual | abstract: gövde yok, alt sınıf zorunlu yazar. virtual: gövde var, alt sınıf isterse değiştirir | |
| Composition | "Sahiptir" ilişkisi; davranışı içerdeki nesneye devret | Arabanın motoru var |
| SRP | Bir sınıfın değişmek için tek bir nedeni olmalı | |
| OCP | Yeni özellik = yeni sınıf, eski kodu açma | Ödeme yöntemleri |
| LSP | Alt sınıf, üst sınıfın sözünü bozmamalı | Penguen uçamaz, kare dikdörtgen değil |
| ISP | Kullanmadığın metoda bağımlı olma; küçük interface'ler | `IDosyaOkuyucu` |
| DIP | Üst seviye kod soyutlamaya bağlı olsun, somut sınıfa değil | Priz ve fiş |
| DI | Bağımlılığı dışarıdan (constructor ile) vermek | DIP değil, bir teknik |
| IoC | Nesne oluşturma kontrolünü framework'e bırakmak | DI container |
| Singleton | Tek nesne; private ctor + static. Gerçekte `AddSingleton` | Thread-safe ol, scoped alma |
| Factory | Nesne oluşturma işini tek yere topla | Keyed services, `IHttpClientFactory` |
| Strategy | Aynı işin farklı yollarını ayrı sınıflara koy, çalışma zamanında seç | Navigasyon rotası |
| Factory vs Strategy | Factory "hangi nesne oluşturulsun", Strategy "iş nasıl yapılsın" | Birlikte kullanılır |
| Decorator | Sınıfı değiştirmeden sarmalayıp davranış ekle | Kahveye süt, cache/log/retry |
| Adapter | Uyumsuz arayüzü kendi arayüzüne uydur | Priz adaptörü |
| Facade | Karmaşık sisteme sade giriş | Otel resepsiyonu |
| Observer | Olay olunca abonelere haber ver | C# `event` |
| Builder | Karmaşık nesneyi adım adım kur | `StringBuilder`, `WebApplication.CreateBuilder` |
| Repository | Veri erişimini iş kodundan ayır | Kütüphane görevlisi |
| Unit of Work | Değişiklikleri topla, tek transaction'da kaydet | Market kasası |
| EF Core | DbSet = repository, DbContext = unit of work | Generic repo çoğu zaman gereksiz |
| GetAll tuzağı | `ToList()` sorgunun bittiği nokta; sonrası bellekte çalışır | Bütün depoyu eve taşımak |
