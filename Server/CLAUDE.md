# CLAUDE.md

Hướng dẫn cho AI assistant khi làm việc trong repo này.

## Tổng quan

DreamCore: core TCP client-server tái sử dụng, cùng kiến trúc với MTS-Server. Cấu trúc `DreamCore/{Library, Server, Client}`.
- `Library/` là thư viện mạng dùng chung, **không sửa**.
- `Server/DreamCore`: ASP.NET Core .NET 10, Serilog, EF Core Pomelo MySQL.
- `Client/Assets/Scripts/Network`: Unity (C# 9, namespace có ngoặc, không dùng primary constructor / collection expression).

## Lệnh

```bash
./dev.sh setup | server | server --mysql | test | migration <Ten> | unity
dotnet test DreamCore.slnx
```

## Quy ước bắt buộc

- Mọi gói tin dùng MemoryPack: server `client.MemSend(tag, model)` / `reader.MemRead<T>()`; Unity `Client.Instance.MemRequestAsync<TResult, TBody>(tag, body)`.
- Request và response cùng tag. Gói server đẩy xuống có tag riêng.
- Tag mới: thêm ở cả `Server/DreamCore/Network/MessageTag.cs` và `Client/Assets/Scripts/Network/MessageTag.cs`, cùng số.
- Model mới: `[MemoryPackable] partial class` ở cả `Server/DreamCore/Network/Models` và `Client/Assets/Scripts/Network/Models`, cùng thứ tự property; thêm property mới ở cuối.
- Gói tin chỉ dùng ở 1 màn hình → `Network/ClientState/*State.cs`. Dùng ở mọi màn hình trong game → `Network/Core/*Handler.cs` (IClientHandler), đăng ký trong `Client.OnEnterGame()` cả 2 phía.
- Lỗi nghiệp vụ: `throw new InvalidException(Strings.X)` và trả `Result{Success=false, Message}`. Câu chữ ở `Localization/`.
- Truy cập DB: `await using var db = await Program.CreateDbAsync();`. Sửa `client.UserData` thì gọi `client.MarkDirty()`.
- Unity: gói tin chạy trên network thread, đụng Unity API phải qua `NetworkManager.Instance.Invoke(...)`.
- Thêm tính năng phải có test trong `DreamCore.Tests` (xem `docs/THEM-TINH-NANG.md`).
