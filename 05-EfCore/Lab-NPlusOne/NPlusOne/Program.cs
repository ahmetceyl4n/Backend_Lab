// N+1 lab'i
// Senaryo: "Son 50 sipariş" ekranı. Her satırda sipariş no, müşteri adı, kalem sayısı ve tutar var.
// Aynı ekran dört farklı şekilde dolduruluyor; her biri için gönderilen SQL sayısı ve süre ölçülüyor.
//
// Kullanım:  dotnet run -c Release --project NPlusOne -- [--gecikme 2] [--sql]
//   --gecikme N : her SQL komutuna N ms yapay ağ gecikmesi ekler (veritabanı ayrı bir sunucudaymış gibi)
//   --sql       : her yöntemin son ölçümünde gönderilen SQL komutlarını ekrana basar

using System.Diagnostics;
using DotnetBackendLab.NPlusOne;
using Microsoft.EntityFrameworkCore;

const int PageSize = 50;
const int Runs = 5;

var latency = ReadIntArg(args, "--gecikme") ?? 0;
var printSql = args.Contains("--sql");
var connectionString = Environment.GetEnvironmentVariable("NPLUSONE_DB")
    ?? "Host=localhost;Port=5434;Database=nplusone;Username=postgres;Password=postgres";

var counter = new QueryCounter();

// Options bir kez kurulup tekrar kullanılır (EF Core her farklı ayar seti için ayrı bir iç servis sağlayıcı kurar).
var eagerOptions = new DbContextOptionsBuilder<ShopDbContext>()
    .UseNpgsql(connectionString)
    .AddInterceptors(counter)
    .Options;

var lazyOptions = new DbContextOptionsBuilder<ShopDbContext>()
    .UseNpgsql(connectionString)
    .UseLazyLoadingProxies()              // navigation property'ye dokununca kendiliğinden sorgu atar
    .AddInterceptors(counter)
    .Options;

await SeedAsync(eagerOptions);

var methods = new (string Name, Func<Task<List<OrderRow>>> Run)[]
{
    ("1. Lazy loading (N+1)",        () => LazyLoadingAsync(lazyOptions)),
    ("2. ToList önce, sonra filtre", () => ToListFirstAsync(lazyOptions)),
    ("3. Include",                   () => IncludeAsync(eagerOptions)),
    ("4. Select ile projeksiyon",    () => ProjectionAsync(eagerOptions)),
};

Console.WriteLine($"Senaryo: son {PageSize} siparişin listesi (müşteri adı + kalem sayısı).");
Console.WriteLine($"Her yöntem {Runs} kez çalıştırılıyor. Yapay gecikme: {latency} ms/sorgu.");
Console.WriteLine();

List<OrderRow>? reference = null;
var results = new List<(string Name, int Queries, double AvgMs)>();

foreach (var (name, run) in methods)
{
    // Isınma turu: bağlantı açma, model oluşturma ve JIT ölçüme karışmasın
    counter.LatencyMs = 0;
    counter.PrintSql = false;
    await run();

    counter.LatencyMs = latency;
    var times = new List<double>();
    for (var i = 0; i < Runs; i++)
    {
        counter.Reset();
        counter.PrintSql = printSql && i == Runs - 1;
        if (counter.PrintSql) Console.WriteLine($"--- {name} ---");

        var sw = Stopwatch.StartNew();
        var rows = await run();
        sw.Stop();
        times.Add(sw.Elapsed.TotalMilliseconds);

        // Dört yöntem de AYNI ekranı üretmeli; üretmezse ölçüm anlamsız olur
        reference ??= rows;
        if (!rows.SequenceEqual(reference))
            throw new InvalidOperationException($"{name} farklı sonuç döndürdü!");
    }

    results.Add((name, counter.Count, times.Average()));
}

Console.WriteLine();
Console.WriteLine($"{"Yöntem",-32} {"SQL sorgusu",12} {"Ort. süre",12}");
Console.WriteLine(new string('-', 58));
foreach (var (name, queries, avg) in results)
    Console.WriteLine($"{name,-32} {queries,12} {avg,9:0.0} ms");

// ---------------------------------------------------------------------------------------------
// 1) N+1: Siparişler tek sorguda gelir; ama her siparişin müşterisi ve kalemleri,
//    ilk dokunulduğu anda AYRI sorgularla yüklenir (lazy loading).
async Task<List<OrderRow>> LazyLoadingAsync(DbContextOptions<ShopDbContext> options)
{
    await using var db = new ShopDbContext(options);
    var orders = await db.Orders
        .OrderByDescending(o => o.CreatedAt)
        .Take(PageSize)
        .ToListAsync();                                                            // 1 sorgu

    return orders
        .Select(o => new OrderRow(o.Id, o.Customer.Name, o.Lines.Count, o.Total))  // her satırda +1 / +2 sorgu
        .ToList();
}

// 2) Bütün tablo belleğe çekilir, sıralama ve Take bellekte yapılır; ardından yine N+1.
async Task<List<OrderRow>> ToListFirstAsync(DbContextOptions<ShopDbContext> options)
{
    await using var db = new ShopDbContext(options);
    var all = await db.Orders.ToListAsync();                                       // BÜTÜN siparişler

    return all
        .OrderByDescending(o => o.CreatedAt)                                       // bellekte
        .Take(PageSize)
        .Select(o => new OrderRow(o.Id, o.Customer.Name, o.Lines.Count, o.Total))
        .ToList();
}

// 3) Include: İlişkili veriler aynı sorguda JOIN ile gelir. Ama bütün kolonlar ve bütün kalemler taşınır.
async Task<List<OrderRow>> IncludeAsync(DbContextOptions<ShopDbContext> options)
{
    await using var db = new ShopDbContext(options);
    var orders = await db.Orders
        .AsNoTracking()
        .OrderByDescending(o => o.CreatedAt)
        .Take(PageSize)
        .Include(o => o.Customer)
        .Include(o => o.Lines)
        .ToListAsync();                                                            // 1 sorgu

    return orders.Select(o => new OrderRow(o.Id, o.Customer.Name, o.Lines.Count, o.Total)).ToList();
}

// 4) Select: Sadece ekranda gereken kolonlar gelir; kalem sayısını veritabanı hesaplar (COUNT).
async Task<List<OrderRow>> ProjectionAsync(DbContextOptions<ShopDbContext> options)
{
    await using var db = new ShopDbContext(options);
    return await db.Orders
        .OrderByDescending(o => o.CreatedAt)
        .Take(PageSize)
        .Select(o => new OrderRow(o.Id, o.Customer.Name, o.Lines.Count, o.Total))  // 1 sorgu
        .ToListAsync();
}

// Örnek veri: 50 müşteri, 200 sipariş, her siparişte 1-5 kalem. Sabit seed: her çalıştırmada aynı veri.
async Task SeedAsync(DbContextOptions<ShopDbContext> options)
{
    await using var db = new ShopDbContext(options);
    await db.Database.EnsureCreatedAsync();          // lab olduğu için migration yerine şemayı doğrudan oluştur
    if (await db.Orders.AnyAsync()) return;

    var random = new Random(42);
    var customers = Enumerable.Range(1, 50).Select(i => new Customer { Name = $"Müşteri {i:00}" }).ToList();
    var products = new[] { "Kahve", "Çay", "Simit", "Poğaça", "Su", "Tost" };
    var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    for (var i = 0; i < 200; i++)
    {
        var order = new Order
        {
            Customer = customers[random.Next(customers.Count)],
            CreatedAt = start.AddMinutes(i * 15),
        };

        var lineCount = random.Next(1, 6);
        for (var j = 0; j < lineCount; j++)
        {
            order.Lines.Add(new OrderLine
            {
                Product = products[random.Next(products.Length)],
                Quantity = random.Next(1, 4),
                UnitPrice = random.Next(20, 120),
            });
        }

        order.Total = order.Lines.Sum(l => l.Quantity * l.UnitPrice);
        db.Orders.Add(order);
    }

    await db.SaveChangesAsync();
    Console.WriteLine("Örnek veri oluşturuldu: 50 müşteri, 200 sipariş.");
}

static int? ReadIntArg(string[] arguments, string name)
{
    var i = Array.IndexOf(arguments, name);
    return i >= 0 && i + 1 < arguments.Length && int.TryParse(arguments[i + 1], out var value) ? value : null;
}
