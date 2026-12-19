using Network.Models;

namespace Network.Callback
{
    public interface IChatCallback
    {
        void OnChatMessage(ChatMessage message);
    }
}
