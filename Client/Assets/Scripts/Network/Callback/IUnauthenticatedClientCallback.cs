using Network.Models;

namespace Network.Callback
{
    /// <summary>
    /// Mọi hàm được gọi trên main thread (qua NetworkManager.Invoke).
    /// </summary>
    public interface IUnauthenticatedClientCallback
    {
        void OnConnectResult(ConnectResult connectResult);
        void OnCheckVersionResult(CheckVersionResult result);
        void OnDisconnect();
        void OnReconnectResult(Result result);
    }
}
