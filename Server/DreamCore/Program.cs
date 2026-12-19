using System.Text;
using DreamCore.Data;
using DreamCore.Network;
using DreamCore.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;

namespace DreamCore;

public static class Program
{
    public static WebApplication App { get; private set; } = null!;
    public static IDbContextFactory<AppDbContext> Db { get; private set; } = null!;

    public static async Task<AppDbContext> CreateDbAsync()
    {
        return await Db.CreateDbContextAsync();
    }

    public static async Task Main(string[] args)
    {
        Console.Title = "DreamCore Server";
        Console.OutputEncoding = Encoding.UTF8;
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Error)
            .Enrich.FromLogContext()
            .WriteTo.Console()
            .WriteTo.File("Logs/dreamcore-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14)
            .CreateLogger();
        try
        {
            var app = Build(args);
            Log.Information("DreamCore server starting on web port {WebPort}", app.Configuration.GetValue("ServerPorts:WebPort", 9481));
            await app.RunAsync();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "DreamCore server terminated unexpectedly");
            throw;
        }
        finally
        {
            await Log.CloseAndFlushAsync();
        }
    }

    /// <summary>
    /// Dựng WebApplication (HTTP + TCP). Tách riêng khỏi Main để test chạy server ngay trong tiến trình test.
    /// </summary>
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
        });
        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(Log.Logger);

        var webPort = builder.Configuration.GetValue("ServerPorts:WebPort", 9481);
        builder.WebHost.UseUrls($"http://*:{webPort}");

        // ---------- Database ----------
        var useInMemory = builder.Configuration.GetValue("Database:UseInMemory", false);
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        if (useInMemory)
        {
            Log.Information("Database: InMemory (dữ liệu mất khi tắt server)");
            builder.Services.AddDbContextFactory<AppDbContext>(options => options.UseInMemoryDatabase("dreamcore"));
        }
        else
        {
            Log.Information("Database configured: {DataSource}", connectionString?.Split(';').FirstOrDefault());
            builder.Services.AddDbContextFactory<AppDbContext>(options =>
            {
                options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString),
                    sqlOptions =>
                    {
                        sqlOptions.CommandTimeout(30);
                        sqlOptions.EnableRetryOnFailure(maxRetryCount: 3);
                    });
            });
        }

        // ---------- HTTP ----------
        // AddApplicationPart: để controller vẫn được tìm thấy khi chạy server trong tiến trình test.
        builder.Services.AddControllers().AddApplicationPart(typeof(Program).Assembly);
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "DreamCore REST API",
                Version = "v1",
                Description = "DreamCore REST API"
            });
        });
        var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("GameCors", policy =>
            {
                policy
                    .WithOrigins(corsOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
        });

        // ---------- Hosted services ----------
        // Startup chạy trước (migrate DB), TcpHostedService chờ Startup.Ready rồi mới mở cổng TCP.
        builder.Services.AddHostedService<Startup>();
        builder.Services.AddHostedService<TcpHostedService>();

        var app = builder.Build();
        App = app;
        Db = app.Services.GetRequiredService<IDbContextFactory<AppDbContext>>();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "DreamCore API");
                c.RoutePrefix = string.Empty;
            });
        }

        app.UseCors("GameCors");
        app.MapControllers();
        return app;
    }
}
