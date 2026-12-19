using DreamCore.Services;

namespace DreamCore.Network;

public class TcpHostedService : IHostedService
{
    private readonly TcpServer tcpServer;

    public TcpHostedService(IConfiguration config)
    {
        var port = config.GetValue("ServerPorts:TcpPort", 6790);
        var versions = config.GetSection("Network:AcceptVersions").Get<string[]>() ?? [];
        tcpServer = new TcpServer(port, versions);
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // Chờ Startup (migrate DB...) xong mới mở cổng TCP.
        await Startup.Ready.Task.WaitAsync(cancellationToken);
        await Task.Run(() => tcpServer.Run(), cancellationToken);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        tcpServer.Stop();
        await tcpServer.SaveClients();
    }
}
