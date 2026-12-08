using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace DotnetBackendLab.NPlusOne;

/// <summary>
/// EF Core'un veritabanına gönderdiği her SELECT komutunu sayar.
/// İsteğe bağlı olarak SQL'i ekrana basar ve her komuta yapay "ağ gecikmesi" ekler:
/// gerçek projelerde veritabanı ayrı bir sunucudadır ve her sorgu bir ağ turu demektir.
/// </summary>
public sealed class QueryCounter : DbCommandInterceptor
{
    public int Count { get; private set; }
    public int LatencyMs { get; set; }
    public bool PrintSql { get; set; }

    public void Reset() => Count = 0;

    // Lazy loading senkron çalışır (o.Customer.Name'e dokununca), bu yüzden iki sürümü de yakalıyoruz.
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        OnCommand(command);
        if (LatencyMs > 0) Thread.Sleep(LatencyMs);
        return result;
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        OnCommand(command);
        if (LatencyMs > 0) await Task.Delay(LatencyMs, cancellationToken);
        return result;
    }

    private void OnCommand(DbCommand command)
    {
        Count++;
        if (PrintSql)
            Console.WriteLine($"   [SQL #{Count}] {command.CommandText.ReplaceLineEndings(" ")}");
    }
}
