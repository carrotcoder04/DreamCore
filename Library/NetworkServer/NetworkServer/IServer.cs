namespace NetworkServer
{
    public interface IServer
    {
        int Port { get; }
        bool IsRunning { get; }
        void Run();
        void Stop();
    }
}