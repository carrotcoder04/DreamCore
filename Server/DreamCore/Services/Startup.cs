using Microsoft.EntityFrameworkCore;
using Serilog;

namespace DreamCore.Services;

/// <summary>
/// Việc chạy 1 lần khi server khởi động: migrate DB, nạp config game...
/// TcpHostedService chờ Ready xong mới mở cổng TCP.
/// </summary>
public class Startup : BackgroundService
{
    public static readonly TaskCompletionSource Ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var db = await Program.CreateDbAsync();
            if (db.Database.IsRelational())
            {
                var pending = (await db.Database.GetPendingMigrationsAsync(stoppingToken)).ToArray();
                if (pending.Length > 0)
                {
                    Log.Information("Applying {Count} migration(s): {Migrations}", pending.Length, string.Join(", ", pending));
                }
                await db.Database.MigrateAsync(stoppingToken);
            }
            else
            {
                await db.Database.EnsureCreatedAsync(stoppingToken);
            }

            // Nạp config game ở đây (GameConfig.Init()...).
            Ready.TrySetResult();
        }
        catch (Exception e)
        {
            Log.Fatal(e, "Startup failed");
            Ready.TrySetException(e);
            throw;
        }
    }
}
