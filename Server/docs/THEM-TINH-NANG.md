# Thêm tính năng mới

Ví dụ thật (đã build + test): **đổi tên hiển thị** trong game. Làm theo đúng 6 bước, lần sau chỉ việc copy.

## Bước 1. Thêm tag ở CẢ 2 file MessageTag

`Server/DreamCore/Network/MessageTag.cs` và `Client/Assets/Scripts/Network/MessageTag.cs`:

```csharp
    // ---- ProfileHandler 400-499 ----
    ChangeDisplayName = 400,
```

Mỗi handler/state giữ 1 dải số (Auth 100-199, Lobby 200-299, Chat 300-399...). Không đổi số tag đã phát hành.

## Bước 2. Thêm model ở CẢ 2 phía

Server `Server/DreamCore/Network/Models/ChangeDisplayName.cs`:

```csharp
using MemoryPack;

namespace DreamCore.Network.Models;

[MemoryPackable]
public partial class ChangeDisplayName
{
    public string Name { get; set; } = string.Empty;
}
```

Unity `Client/Assets/Scripts/Network/Models/ChangeDisplayName.cs` (Unity dùng C# 9: namespace có ngoặc):

```csharp
using MemoryPack;

namespace Network.Models
{
    [MemoryPackable]
    public partial class ChangeDisplayName
    {
        public string Name { get; set; } = string.Empty;
    }
}
```

Response dùng lại `Result` (Success + Message). Cần trả thêm dữ liệu thì tạo `XxxResult : Result` ở cả 2 phía.

## Bước 3. Server: handler

Gói tin dùng ở mọi màn hình trong game → **core handler** (`Network/Core`). Chỉ dùng ở 1 màn hình → thêm `if (tag == ...)` vào **state** tương ứng (`Network/ClientState`).

`Server/DreamCore/Network/Core/ProfileHandler.cs`:

```csharp
using DreamCore.Network.Models;

namespace DreamCore.Network.Core;

public class ProfileHandler(Client client) : IClientHandler
{
    public void OnEnter()
    {
    }

    public void Handle(Message<MessageTag> message)
    {
        var tag = message.Tag;
        var reader = message.Reader;
        if (tag == MessageTag.ChangeDisplayName)
        {
            var request = reader.MemRead<ChangeDisplayName>();
            var name = request.Name?.Trim() ?? string.Empty;
            if (name.Length < 2 || name.Length > 32)
            {
                client.MemSend(MessageTag.ChangeDisplayName, new Result { Success = false, Message = "Tên từ 2 đến 32 ký tự" });
                return;
            }
            lock (client.StateLock)
            {
                client.UserData!.DisplayName = name;
                client.MarkDirty();
            }
            client.MemSend(MessageTag.ChangeDisplayName, new Result { Success = true });
        }
    }

    public void OnLeave()
    {
    }

    public void OnDisconnect(IProtocol<MessageTag> protocol)
    {
    }

    private static readonly MessageTag[] handlers = { MessageTag.ChangeDisplayName };
    public MessageTag[] HandleTag => handlers;
}
```

Đăng ký trong `Client.OnEnterGame()` và gỡ trong `Client.OnLeaveGame()` (`Server/DreamCore/Network/Client.cs`):

```csharp
        module.RemoveHandler<ProfileHandler>();
        module.AddHandler(new ProfileHandler(this));
```
```csharp
        CoreModule.RemoveHandler<ProfileHandler>();
```

`client.MarkDirty()` báo cho vòng lưu 10 giây/lần ghi `UserData` xuống DB (giống `SaveChanges` của MTS).

## Bước 4. Unity: handler + gọi từ UI

`Client/Assets/Scripts/Network/Core/ProfileHandler.cs`:

```csharp
using System.Threading.Tasks;
using Network.Models;

namespace Network.Core
{
    public class ProfileHandler : IClientHandler
    {
        public async Task<Result> ChangeDisplayName(string name)
        {
            var request = new ChangeDisplayName() { Name = name };
            return await Client.Instance.MemRequestAsync<Result, ChangeDisplayName>(MessageTag.ChangeDisplayName, request);
        }

        public void OnEnter()
        {
        }

        public void Handle(Message<MessageTag> message)
        {
        }

        public void OnLeave()
        {
        }

        public void OnDisconnect(IProtocol<MessageTag> protocol)
        {
        }

        private static readonly MessageTag[] handlers = new MessageTag[0];
        public MessageTag[] HandleTag => handlers;
    }
}
```

Đăng ký trong `Client.OnEnterGame()` (`Client/Assets/Scripts/Network/Client.cs`):

```csharp
            module.RemoveHandler<ProfileHandler>();
            module.AddHandler(new ProfileHandler());
```

Gọi từ UI (main thread):

```csharp
var result = await Client.Instance.GetHandler<ProfileHandler>().ChangeDisplayName("Kiếm Thánh");
if (!result.Success) Debug.Log(result.Message);
```

Server chủ động đẩy gói xuống (giống `ChatMessage`)? Khai báo tag đó trong `HandleTag` của handler Unity, đọc bằng `message.Reader.MemRead<T>()` trong `Handle`, rồi `NetworkManager.Instance.Invoke(...)` để cập nhật UI.

## Bước 5. Test

`Server/DreamCore.Tests/ProfileTests.cs`:

```csharp
using DreamCore.Network;
using DreamCore.Network.Models;

namespace DreamCore.Tests;

[Collection("Server")]
public class ProfileTests(ServerFixture server)
{
    [Fact]
    public async Task ChangeDisplayName_IsSavedAndShownToOthers()
    {
        var username = "p" + Guid.NewGuid().ToString("N")[..12];
        using var client = await TestClient.ConnectAsync(server.TcpPort);
        await client.RegisterAndLogin(username);
        await client.Request<PlayResult, Empty>(MessageTag.PlayRequest, new Empty());

        var result = await client.Request<Result, ChangeDisplayName>(MessageTag.ChangeDisplayName, new ChangeDisplayName { Name = "Kiếm Thánh" });
        Assert.True(result.Success, result.Message);

        var online = await client.Request<OnlinePlayers, Empty>(MessageTag.GetOnlinePlayers, new Empty());
        Assert.Contains(online.Players, x => x.DisplayName == "Kiếm Thánh");
    }
}
```

```bash
./dev.sh test
```

## Bước 6. Cần thêm cột DB?

1. Thêm property vào entity, ví dụ `Models/UserData.cs`: `public long Gold { get; set; }`
2. `./dev.sh migration AddGold` → sinh file trong `Migrations/` (commit file này).
3. Chạy server: `Startup` tự áp migration. Bảng mới: thêm `DbSet<...>` vào `Data/AppDbContext.cs` rồi làm như trên.

## Checklist trước khi push

- [ ] Tag mới có ở cả 2 `MessageTag.cs`, cùng số
- [ ] Model có ở cả 2 phía, cùng thứ tự property (thêm property thì thêm ở **cuối**)
- [ ] Union mới (`ILogin`...) cùng số `MemoryPackUnion` ở 2 phía
- [ ] Câu chữ gửi client nằm trong `Localization` (`Strings.Xxx`)
- [ ] Có test, `./dev.sh test` xanh
