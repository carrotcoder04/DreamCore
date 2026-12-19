using System;
using Network.Callback;
using Network.Models;
using UnityEngine;

namespace Network
{
    /// <summary>
    /// Tự kết nối lại khi rớt mạng: mở socket mới, gửi Reconnect{Id, Key}. Server giữ phiên 5 phút nên
    /// người chơi quay lại đúng state đang chơi, không phải đăng nhập lại.
    /// UI: nghe StatusChanged (hiện chữ "Đang kết nối lại...") và ReconnectFinished (true = thành công).
    /// </summary>
    public class ReconnectManager : MonoBehaviour, IUnauthenticatedClientCallback
    {
        [SerializeField] private bool autoReconnect = true;
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private string disconnectMessage = "Mất kết nối tới máy chủ";
        [SerializeField] private string reconnectingMessage = "Đang kết nối lại...";
        [SerializeField] private string reconnectAuthenticatingMessage = "Đang xác thực kết nối...";
        [SerializeField] private string reconnectWaitingResultMessage = "Đang chờ phản hồi từ máy chủ...";
        [SerializeField] private string reconnectRetryMessage = "Thử kết nối lại sau giây lát...";
        [SerializeField] private string reconnectSuccessMessage = "Kết nối lại thành công";
        [SerializeField] private string reconnectFailedMessage = "Không thể kết nối lại";
        [SerializeField] private int maxTry = 3;
        [SerializeField] private float retryDelay = 2f;
        private int currentTry;
        private bool isReconnecting;
        private bool waitingReconnectResult;
        private Client registeredClient;

        public event Action<string> StatusChanged;
        public event Action<bool, string> ReconnectFinished;
        public bool IsReconnecting => isReconnecting;

        public void OnConnectResult(ConnectResult connectResult)
        {
            if (!isReconnecting || !waitingReconnectResult)
            {
                return;
            }

            if (connectResult.Success)
            {
                return;
            }

            waitingReconnectResult = false;
            RetryOrFail(connectResult.Message);
        }

        public void OnCheckVersionResult(CheckVersionResult result)
        {
        }

        public void OnReconnectResult(Result result)
        {
            if (!isReconnecting)
            {
                return;
            }

            waitingReconnectResult = false;
            if (result.Success)
            {
                CompleteReconnect(result.Message);
                return;
            }

            RetryOrFail(result.Message);
        }

        public void OnDisconnect()
        {
            if (Client.Instance != null && Client.Instance.IsLogout)
            {
                return;
            }

            if (isReconnecting)
            {
                if (waitingReconnectResult)
                {
                    SetStatus(reconnectWaitingResultMessage);
                }

                return;
            }

            SetStatus(disconnectMessage);
            if (autoReconnect)
            {
                StartReconnect();
            }
        }

        public void Register(Client client)
        {
            if (registeredClient != null)
            {
                registeredClient.OnDisconnect -= OnDisconnect;
            }

            registeredClient = client;
            client.OnDisconnect += OnDisconnect;
        }

        public void StartReconnect()
        {
            if (isReconnecting)
            {
                return;
            }

            isReconnecting = true;
            currentTry = 0;
            SetStatus(reconnectingMessage);
            StartReconnectAttempt();
        }

        private async void StartReconnectAttempt()
        {
            if (!isReconnecting)
            {
                return;
            }

            var totalTry = maxTry > 0 ? maxTry : 3;
            if (currentTry >= totalTry)
            {
                FailReconnect(reconnectFailedMessage);
                return;
            }

            currentTry++;
            waitingReconnectResult = true;
            SetStatus(BuildProgressMessage(reconnectingMessage, currentTry, totalTry));
            await GetNetworkManager().Connect(this, true);

            if (!isReconnecting || !waitingReconnectResult)
            {
                return;
            }

            SetStatus(BuildProgressMessage(reconnectAuthenticatingMessage, currentTry, totalTry));
            var net = GetNetworkManager();
            var request = new Reconnect(net.Id, net.Key);
            if (!net.SendReconnect(request))
            {
                waitingReconnectResult = false;
                RetryOrFail(reconnectFailedMessage);
                return;
            }

            SetStatus(BuildProgressMessage(reconnectWaitingResultMessage, currentTry, totalTry));
        }

        private void RetryOrFail(string message)
        {
            var totalTry = maxTry > 0 ? maxTry : 3;
            if (currentTry >= totalTry)
            {
                FailReconnect(string.IsNullOrEmpty(message) ? reconnectFailedMessage : message);
                return;
            }

            var retryMessage = string.IsNullOrEmpty(message)
                ? reconnectRetryMessage
                : $"{message}\n{reconnectRetryMessage}";
            SetStatus(BuildProgressMessage(retryMessage, currentTry + 1, totalTry));
            Invoke(nameof(StartReconnectAttempt), retryDelay);
        }

        private void CompleteReconnect(string message)
        {
            CancelInvoke(nameof(StartReconnectAttempt));
            isReconnecting = false;
            waitingReconnectResult = false;
            currentTry = 0;
            var text = string.IsNullOrEmpty(message) ? reconnectSuccessMessage : message;
            SetStatus(text);
            ReconnectFinished?.Invoke(true, text);
        }

        private void FailReconnect(string message)
        {
            CancelInvoke(nameof(StartReconnectAttempt));
            isReconnecting = false;
            waitingReconnectResult = false;
            var text = string.IsNullOrEmpty(message) ? reconnectFailedMessage : message;
            SetStatus(text);
            ReconnectFinished?.Invoke(false, text);
        }

        private void SetStatus(string message)
        {
            Debug.Log($"[Reconnect] {message}");
            StatusChanged?.Invoke(message);
        }

        private string BuildProgressMessage(string message, int tryIndex, int totalTry)
        {
            return $"{message} ({tryIndex}/{totalTry})";
        }

        private NetworkManager GetNetworkManager()
        {
            return networkManager != null ? networkManager : NetworkManager.Instance;
        }

        private void OnDestroy()
        {
            CancelInvoke(nameof(StartReconnectAttempt));
            if (registeredClient != null)
            {
                registeredClient.OnDisconnect -= OnDisconnect;
            }
        }
    }
}
