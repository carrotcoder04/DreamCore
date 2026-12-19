using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using DreamCore.Network;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

namespace DreamCore.Tests;

/// <summary>
/// Chạy server thật (HTTP + TCP) ngay trong tiến trình test, cổng ngẫu nhiên.
/// Mặc định DB InMemory. Đặt biến môi trường DREAMCORE_TEST_MYSQL="Server=...;" để chạy toàn bộ test trên MySQL.
/// </summary>
public class ServerFixture : IAsyncLifetime
{
    public const string Version = "test_v1";
    public WebApplication App { get; private set; } = null!;
    public int TcpPort => TcpServer.Instance.Port;
    public string WebUrl { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var args = new List<string>
        {
            "--environment=Development",
            "--ServerPorts:TcpPort=0",
            "--ServerPorts:WebPort=0",
            $"--Network:AcceptVersions:0={Version}",
        };
        var mysql = Environment.GetEnvironmentVariable("DREAMCORE_TEST_MYSQL");
        if (string.IsNullOrWhiteSpace(mysql))
        {
            args.Add("--Database:UseInMemory=true");
        }
        else
        {
            args.Add("--Database:UseInMemory=false");
            args.Add($"--ConnectionStrings:DefaultConnection={mysql}");
        }

        App = Program.Build(args.ToArray());
        await App.StartAsync();
        var addresses = App.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        WebUrl = addresses.Addresses.First().Replace("[::]", "localhost").Replace("0.0.0.0", "localhost");
    }

    public async Task DisposeAsync()
    {
        await App.StopAsync();
        await App.DisposeAsync();
    }
}

[CollectionDefinition("Server")]
public class ServerCollection : ICollectionFixture<ServerFixture>
{
}
