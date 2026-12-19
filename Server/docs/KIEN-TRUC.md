# Kiến trúc

Giống MTS từng file. Ai đã làm MTS đọc lướt là hiểu.

## Server (`Server/DreamCore`)

```
Program.cs                 WebApplication (HTTP + TCP chung 1 process), Serilog tĩnh, Program.Db / CreateDbAsync()
GlobalUsings.cs            global using Network; Network.Extensions; Network.Extensions.MemoryPack
Data/AppDbContext.cs       EF Core (Pomelo MySQL). AppDbContextFactory cho lệnh dotnet ef
Migrations/                EF migration (tự chạy khi server khởi động - Services/Startup.cs)
Models/                    Entity DB (UserData, LocalAccount) + Reconnect
Network/
  MessageTag.cs            Mã gói tin (copy y hệt sang Unity)
  TcpHostedService.cs      IHostedService: mở TcpServer sau khi Startup xong
  TcpServer.cs             BaseTcpServer: unauthenticatedClients / clients / disconnectedClients
  TcpClient.cs             Tcp<MessageTag> + sự kiện ReconnectedSuccess
  ClientConnection.cs      BaseClient<MessageTag> có TcpClient
  UnauthenticatedClient.cs ConnectState → CheckVersionState (state private)
  Client.cs                Đã xác thực: stateModule + CoreModule, SaveChanges 10s/lần
  ClientState/             IClientState, MessageState, AuthState, LobbyState
  Core/                    IClientHandler: SessionHandler (ping), ChatHandler
  Models/                  Gói tin [MemoryPackable]
Controllers/               REST API (StatusController: GET /api/status)
Localization/              Strings.X (tiếng Việt / tiếng Anh)
Exceptions/InvalidException  Lỗi nghiệp vụ → trả về client trong Result.Message
Utils/                     GenerateSecureString, PasswordService
```

## Vòng đời 1 kết nối

```
Unity                                   Server
-----                                   ------
TCP connect  ─────────────────────────► TcpServer.OnAccept → UnauthenticatedClient (ConnectState, 5s phải gửi Connect)
Connect      ─────────────────────────► ConnectResult{Id, Key}  (Unity lưu Id/Key để reconnect)
CheckVersion{Version} ────────────────► CheckVersionResult      (Network:AcceptVersions trong appsettings)
                                        TcpServer.AuthenticatedSuccess → new Client(...) + AuthState
RegisterRequest / LoginRequest ───────► AuthState  (login lần 2 ở máy khác → máy cũ nhận Kick)
PlayRequest ──────────────────────────► LobbyState + Client.OnEnterGame() thêm ChatHandler...
ChatSend ─────────────────────────────► ChatHandler → ChatMessage cho mọi người trong game
Ping (15s) ◄────────────────────────── SessionHandler; Unity trả Pong. 45s không Pong → ngắt
```

**Rớt mạng:** server chuyển `Client` vào `disconnectedClients` 5 phút (vẫn giữ state, UserData). Unity `ReconnectManager` mở socket mới, **không** gửi Connect mà gửi `Reconnect{Id, Key}` → server `TcpClient.Reconnect(...)` gắn socket mới vào `Client` cũ → người chơi tiếp tục đúng chỗ. Quá 5 phút → phải đăng nhập lại.

## State và Core handler (2 module của Client)

| | `ClientState/` (stateModule) | `Core/` (CoreModule) |
|---|---|---|
| Số lượng chạy cùng lúc | đúng 1 | nhiều |
| Ví dụ | AuthState, LobbyState, (MTS: SelectCharacter, AllMaps, Combat...) | SessionHandler, ChatHandler, (MTS: InventoryHandler, MailHandler...) |
| Chuyển / thêm | `client.ChangeState(new XxxState(client))` | `CoreModule.AddHandler(...)` trong `Client.OnEnterGame()` |
| Dùng khi | gói tin chỉ hợp lệ ở 1 màn hình | gói tin dùng ở mọi màn hình trong game |

## Quy ước gói tin (giống MTS)

- **Request và response cùng 1 tag.** Unity: `MemRequestAsync<Result, Body>(tag, body)`; server: `client.MemSend(tag, result)`.
- Gói server chủ động đẩy (ChatMessage, Kick, Ping) có tag riêng, Unity bắt trong `Handle(...)` của handler.
- Mỗi model có ở **cả 2 phía**, cùng tên, cùng thứ tự property: `Server/DreamCore/Network/Models` và `Client/Assets/Scripts/Network/Models`.
  - Bên server model có thể chứa logic (ví dụ `LoginWithUsernamePassword.Login`), bên Unity chỉ có dữ liệu.
  - MemoryPack ghi theo **thứ tự property**: thêm property mới thì thêm ở **cuối**, cả 2 phía.
- Mọi lỗi nghiệp vụ: `throw new InvalidException(Strings.Xxx)` → bắt ở state → `Result{Success=false, Message}`.
- Không gửi 2 request **cùng tag** cùng lúc (response khớp theo tag).

## Unity (`Client/Assets/Scripts/Network`)

```
NetworkManager.cs          MonoBehaviour: Connect(), Invoke() đưa việc về main thread, Id/Key
ServerConfig.cs            ScriptableObject Host/Port (Development cho Editor, Release cho bản build)
ReconnectManager.cs        Tự kết nối lại (maxTry, retryDelay), sự kiện StatusChanged / ReconnectFinished
UnauthenticatedClient.cs   ConnectState → CheckVersionState
Client.cs                  Client.Instance, State, CoreModule, OnEnterGame()
ClientConnection.cs        AdoptReconnected: nhận socket mới khi reconnect (tránh 2 vòng đọc trên Mono)
RequestExtensions.cs       MemRequestAsync<TResult, TBody>: đọc kết quả ngay trên network thread
Callback/                  IUnauthenticatedClientCallback, IAuthCallback, IChatCallback
ClientState/               AuthState (Register/Login/Logout/Play), LobbyState (GetOnlinePlayers/LeaveLobby)
Core/                      SessionHandler (Pong, Kick), ChatHandler
Models/                    Bản sao model server (namespace Network.Models)
Extensions/MemoryPack/     Mã nguồn MemSend/MemRead (bản Unity, MemRead log payload khi lỗi)
Demo/NetworkDemo.cs        Màn hình test OnGUI
Plugins/Network.dll        Build từ Library (bỏ Extensions/MemoryPack) bằng ./dev.sh unity
```

**Luồng thread:** gói tin đến trên network thread. Đụng tới Unity (UI, GameObject, `Application.*`) phải qua `NetworkManager.Instance.Invoke(() => ...)`. Các hàm `async` trong AuthState/LobbyState gọi từ main thread thì sau `await` đã ở lại main thread.

## HTTP

Cùng process với TCP (giống MTS). Thêm controller vào `Controllers/`, kế thừa `Controller` (có `Success(data)` / `Fail(message)`). Swagger bật ở môi trường Development: http://localhost:9490
