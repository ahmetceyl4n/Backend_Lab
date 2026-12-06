// Basit yük testi aracı: N sanal kullanıcı, belirli bir süre boyunca durmadan istek atar.
// Kullanım: dotnet run --project LoadTester -- <endpoint> [kullanıcı=200] [saniye=30] [baseUrl=http://localhost:5000]
// Örnek:    dotnet run --project LoadTester -- /tracking/blocking 200 30

using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;

var endpoint = args.ElementAtOrDefault(0) ?? "/tracking/async";
var users = int.Parse(args.ElementAtOrDefault(1) ?? "200");
var seconds = int.Parse(args.ElementAtOrDefault(2) ?? "30");
var baseUrl = args.ElementAtOrDefault(3) ?? "http://localhost:5000";

using var http = new HttpClient(new SocketsHttpHandler { MaxConnectionsPerServer = int.MaxValue })
{
    BaseAddress = new Uri(baseUrl),
    Timeout = TimeSpan.FromSeconds(10)          // 10 sn içinde cevap gelmezse "zaman aşımı" sayılır
};

await http.PostAsync("/stats/reset", null);
Console.WriteLine($"Yük testi: {endpoint}, {users} eşzamanlı kullanıcı, {seconds} saniye");

var latencies = new List<double>();
var latencyLock = new object();
var timeouts = 0;
var errors = 0;
var end = DateTime.UtcNow.AddSeconds(seconds);

// Her sanal kullanıcı: istek at → cevabı bekle → hemen tekrar
var virtualUsers = Enumerable.Range(0, users).Select(async _ =>
{
    while (DateTime.UtcNow < end)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var response = await http.GetAsync(endpoint);
            response.EnsureSuccessStatusCode();
            lock (latencyLock) latencies.Add(sw.Elapsed.TotalMilliseconds);
        }
        catch (TaskCanceledException) { Interlocked.Increment(ref timeouts); }
        catch (HttpRequestException) { Interlocked.Increment(ref errors); }
    }
});

var total = Stopwatch.StartNew();
await Task.WhenAll(virtualUsers);
total.Stop();

latencies.Sort();
double Percentile(double p) => latencies.Count == 0 ? 0 : latencies[(int)Math.Min(latencies.Count - 1, p * latencies.Count)];

Console.WriteLine();
Console.WriteLine($"Başarılı istek     : {latencies.Count}");
Console.WriteLine($"İstek / saniye     : {latencies.Count / total.Elapsed.TotalSeconds:0.0}");
Console.WriteLine($"Süre (medyan)      : {Percentile(0.50):0} ms");
Console.WriteLine($"Süre (p95)         : {Percentile(0.95):0} ms");
Console.WriteLine($"Süre (en uzun)     : {(latencies.Count == 0 ? 0 : latencies[^1]):0} ms");
Console.WriteLine($"Zaman aşımı (>10s) : {timeouts}");
Console.WriteLine($"Diğer hata         : {errors}");

// Testten sonra havuzun durumunu API'den oku
var stats = await http.GetFromJsonAsync<JsonElement>("/stats");
Console.WriteLine();
Console.WriteLine($"ThreadPool en yüksek thread sayısı : {stats.GetProperty("maxThreads").GetInt32()}");
Console.WriteLine($"ThreadPool en uzun kuyruk          : {stats.GetProperty("maxQueue").GetInt64()}");
Console.WriteLine("Zaman çizelgesi:");
foreach (var line in stats.GetProperty("timeline").EnumerateArray())
    Console.WriteLine("  " + line.GetString());
