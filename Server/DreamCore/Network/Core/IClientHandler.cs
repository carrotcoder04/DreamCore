namespace DreamCore.Network.Core;

/// <summary>
/// Handler chạy song song với state (CoreMessageHandler). Mỗi handler khai báo các tag nó nhận trong HandleTag.
/// </summary>
public interface IClientHandler : ICoreMessageHandler<MessageTag>
{
}
