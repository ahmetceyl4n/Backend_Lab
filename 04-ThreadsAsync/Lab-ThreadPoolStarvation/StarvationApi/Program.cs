// Threadpool starvation lab'i: Aynı işi yapan iki endpoint.
// İkisi de "dış kargo API'sinin" 1 saniyede cevap vermesini bekliyor; tek fark bekleme şekli.
//   /tracking/async    → await ile bekler: beklerken thread havuza döner.
//   /tracking/blocking → .Wait() ile bekler: thread 1 saniye boyunca bloklanır (.Result ile aynı etki).

var builder = WebApplication.CreateBuilder(args);

// İsteğe bağlı "yama" deneyi: --min-threads 300 verilirse havuz baştan 300 thread ile başlar.
var minThreads = builder.Configuration.GetValue<int?>("min-threads");
if (minThreads is int n)
{
    ThreadPool.GetMinThreads(out _, out var io);
    ThreadPool.SetMinThreads(n, io);
}

var app = builder.Build();
var stats = new PoolStats();
stats.StartSampling();   // havuzun durumunu ayrı (havuz dışı) bir thread'de ölçer

// Dış kargo API'sinin taklidi: her sorgu 1 saniye sürüyor.
static Task CallCarrierApiAsync() => Task.Delay(TimeSpan.FromSeconds(1));

app.MapGet("/tracking/async", async () =>
{
    await CallCarrierApiAsync();                 // ✅ beklerken thread serbest
    return "Gönderi yolda";
});

app.MapGet("/tracking/blocking", () =>
{
    CallCarrierApiAsync().Wait();                // ❌ sync-over-async: thread bloklanıyor
    return "Gönderi yolda";
});

// Ölçüm uç noktaları (yük testinden sonra okunur)
app.MapGet("/stats", () => stats.Snapshot());
app.MapPost("/stats/reset", () => { stats.Reset(); return Results.NoContent(); });

ThreadPool.GetMinThreads(out var minWorker, out _);
Console.WriteLine($"İşlemci çekirdeği: {Environment.ProcessorCount}, havuzun minimum thread sayısı: {minWorker}");

app.Run();

/// <summary>
/// ThreadPool'u her 250 ms'de bir örnekler. Örnekleme havuzun DIŞINDAKİ ayrı bir thread'de yapılır;
/// havuz aç kaldığında ölçüm de aç kalmasın diye.
/// </summary>
sealed class PoolStats
{
    private readonly object _lock = new();
    private int _maxThreads;
    private long _maxQueue;
    private readonly List<string> _timeline = new();
    private DateTime _start = DateTime.UtcNow;

    public void StartSampling()
    {
        var thread = new Thread(() =>
        {
            var tick = 0;
            while (true)
            {
                var threads = ThreadPool.ThreadCount;
                var queue = ThreadPool.PendingWorkItemCount;
                lock (_lock)
                {
                    _maxThreads = Math.Max(_maxThreads, threads);
                    _maxQueue = Math.Max(_maxQueue, queue);
                    if (tick++ % 4 == 0)   // saniyede bir satır
                        _timeline.Add($"{(DateTime.UtcNow - _start).TotalSeconds,5:0}s  thread: {threads,4}  kuyruk: {queue,6}");
                }
                Thread.Sleep(250);
            }
        }) { IsBackground = true, Name = "pool-sampler" };
        thread.Start();
    }

    public void Reset()
    {
        lock (_lock)
        {
            _maxThreads = ThreadPool.ThreadCount;
            _maxQueue = 0;
            _timeline.Clear();
            _start = DateTime.UtcNow;
        }
    }

    public object Snapshot()
    {
        lock (_lock)
            return new { MaxThreads = _maxThreads, MaxQueue = _maxQueue, CurrentThreads = ThreadPool.ThreadCount, Timeline = _timeline.ToArray() };
    }
}
