using UnityEngine;

namespace Network
{
    /// <summary>
    /// Tạo bằng chuột phải > Create > Configs/ServerConfig. Một file cho Development (Editor), một file cho Release (build).
    /// </summary>
    [CreateAssetMenu(fileName = "ServerConfig", menuName = "Configs/ServerConfig")]
    public class ServerConfig : ScriptableObject
    {
        [field: SerializeField] public string Host { get; private set; } = "127.0.0.1";
        [field: SerializeField] public int Port { get; private set; } = 6790;
    }
}
