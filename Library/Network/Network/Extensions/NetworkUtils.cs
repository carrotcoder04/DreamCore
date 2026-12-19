using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Network.Extensions
{
    public static class NetworkUtils
    {
        public static bool IsPortInUse(int port)
        {
            var ipProps = IPGlobalProperties.GetIPGlobalProperties();
            foreach (var endPoint in ipProps.GetActiveTcpListeners())
                if (endPoint.Port == port)
                    return true;
            foreach (var endPoint in ipProps.GetActiveUdpListeners())
                if (endPoint.Port == port)
                    return true;
            return false;
        }
        public static IPEndPoint CreateEndPoint(string host, int port)
        {
            if (IPAddress.TryParse(host, out var ipAddress))
                return new IPEndPoint(ipAddress, port);

            var addresses = Dns.GetHostAddresses(host);
            var ipv4 = addresses.FirstOrDefault();
            if (ipv4 == null)
                throw new Exception($"Không thể phân giải địa chỉ IP từ host '{host}'");
            return new IPEndPoint(ipv4, port);
        }
        public static IPAddress GetLocalIp()
        {
            string hostName = Dns.GetHostName();
            var addresses = Dns.GetHostAddresses(hostName);
            var localIp = addresses.FirstOrDefault(ip =>
                ip.AddressFamily == AddressFamily.InterNetwork);
            return localIp;
        }
        public static IPAddress GetPublicIp()
        {
            using var http = new HttpClient();
            string publicIp = http.GetStringAsync("http://api.ipify.org").GetAwaiter().GetResult();
            return IPAddress.Parse(publicIp);
        }
    }
}
