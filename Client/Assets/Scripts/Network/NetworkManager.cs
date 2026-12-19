using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Network.Callback;
using Network.Extensions.MemoryPack;
using Network.Models;
using UnityEngine;

namespace Network
{
    /// <summary>
    /// Đặt 1 GameObject NetworkManager trong scene đầu tiên (DontDestroyOnLoad).
    /// Kéo 2 ServerConfig (Development cho Editor, Release cho bản build) và ReconnectManager vào Inspector.
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        [SerializeField] private ServerConfig developmentServerConfig;
        [SerializeField] private ServerConfig releaseServerConfig;
        [SerializeField] private string connectFailMessage = "Không kết nối được máy chủ";
        [SerializeField] private float connectTimeoutSeconds = 10f;
        [SerializeField] private ReconnectManager reconnectManager;

        private ServerConfig ServerConfig
        {
            get
            {
#if UNITY_EDITOR
                return developmentServerConfig;
#else
                return releaseServerConfig;
#endif
            }
        }

        private string host => ServerConfig != null ? ServerConfig.Host : "127.0.0.1";
        private int port => ServerConfig != null ? ServerConfig.Port : 6790;
#if UNITY_IPHONE
        private string platform => "ios";
#else
        private string platform => "apk";
#endif
        // Đọc sẵn ở Awake: Application.version chỉ gọi được trên main thread.
        public string Version { get; private set; }

        private readonly Queue<Action> actionQueue = new Queue<Action>();
        public static NetworkManager Instance { get; private set; }
        private UnauthenticatedClient unauthenticatedClient;
        private Client client;
        public int Id { get; private set; }
        public string Key { get; private set; }
        public Client Client => client;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Version = $"{platform}_v{Application.version}";
            DontDestroyOnLoad(gameObject);
        }

        public async Task Connect(IUnauthenticatedClientCallback callback, bool reconnect = false)
        {
            System.Net.Sockets.TcpClient tcpClient = null;
            try
            {
                unauthenticatedClient = null;
                tcpClient = new System.Net.Sockets.TcpClient();
                var connectTask = tcpClient.ConnectAsync(host, port);
                var timeoutMilliseconds = Mathf.Max(1, connectTimeoutSeconds) * 1000f;
                var completedTask = await Task.WhenAny(connectTask, Task.Delay((int)timeoutMilliseconds));
                if (completedTask != connectTask)
                {
                    tcpClient.Close();
                    _ = connectTask.ContinueWith(task => { }, TaskContinuationOptions.OnlyOnFaulted);
                    throw new TimeoutException($"Kết nối quá thời gian chờ sau {connectTimeoutSeconds:0.##} giây");
                }

                await connectTask;
                unauthenticatedClient = new UnauthenticatedClient(tcpClient, callback, reconnect);
            }
            catch (Exception e)
            {
                Debug.LogWarning(e.Message);
                tcpClient?.Close();
                callback.OnConnectResult(new ConnectResult() { Success = false, Message = connectFailMessage });
            }
        }

        public bool SendReconnect(Reconnect reconnect)
        {
            if (unauthenticatedClient == null)
            {
                return false;
            }

            unauthenticatedClient.TcpClient.MemSend(MessageTag.Reconnect, reconnect);
            return true;
        }

        private void Update()
        {
            while (true)
            {
                Action action;
                lock (actionQueue)
                {
                    if (actionQueue.Count == 0) break;
                    action = actionQueue.Dequeue();
                }
                try
                {
                    action.Invoke();
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
            }
        }

        public void SetIdentity(int id, string key)
        {
            Id = id;
            Key = key;
        }

        // Gọi trên network thread ngay khi CheckVersion hợp lệ.
        public void AuthenticatedSuccess()
        {
            client = new Client(unauthenticatedClient);
            Invoke(() =>
            {
                if (reconnectManager != null)
                {
                    reconnectManager.Register(client);
                }
            });
        }

        public void ReconnectSuccess()
        {
            // Không dùng TcpClient.Reconnect: nó tạo vòng đọc thứ hai trên cùng socket (xem AdoptReconnected).
            client.AdoptReconnected(unauthenticatedClient);
        }

        /// <summary>Đưa action về main thread (chạy ở Update kế tiếp).</summary>
        public void Invoke(Action action)
        {
            lock (actionQueue)
            {
                actionQueue.Enqueue(action);
            }
        }

        private void OnApplicationQuit()
        {
            if (client != null)
            {
                client.SetLogout(true);
                client.TcpClient?.Disconnect();
            }
        }
    }
}
