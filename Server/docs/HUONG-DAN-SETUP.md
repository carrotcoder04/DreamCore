# Hướng dẫn setup chi tiết

Đọc [BAT-DAU-NHANH.md](BAT-DAU-NHANH.md) trước. File này là phần tra cứu.

## 1. Công cụ dev (`dev.sh` / `dev.cmd`)

Chạy trong `DreamCore/Server`. macOS/Linux: `./dev.sh <lệnh>`, Windows: `dev <lệnh>`.

| Lệnh | Làm gì |
|---|---|
| `check` | Kiểm tra .NET 10, thư mục `../Library`, Docker, MySQL |
| `setup` | `check` + build + test. Chạy đầu tiên sau khi clone |
| `server` | Chạy server, DB trong RAM (profile `DreamCore-RAM`) |
| `server --mysql` | Chạy server với MySQL (profile `DreamCore-Dev`) |
| `db` | `docker compose up -d` (MySQL 8.4, user/pass `dreamcore`/`dreamcore`, DB `dreamcore`) |
| `test` | Chạy toàn bộ test |
| `migration <Ten>` | `dotnet ef migrations add <Ten>` (tự cài dotnet-ef 9.0.3 nếu chưa có) |
| `unity [thư-mục]` | Chuẩn bị project Unity (mặc định `../Client`) |

## 2. Cấu hình server (`Server/DreamCore/appsettings*.json`)

| Khoá | Mặc định | Ý nghĩa |
|---|---|---|
| `ServerPorts:WebPort` | 9490 | HTTP (REST + Swagger) |
| `ServerPorts:TcpPort` | 6790 | TCP cho Unity |
| `Network:AcceptVersions` | `[]` | Danh sách version client được vào, dạng `apk_v1.0.0` / `ios_v1.0.0` (= `{platform}_v{Application.version}`). Rỗng = cho tất cả |
| `Database:UseInMemory` | false | true = không cần MySQL, mất dữ liệu khi tắt |
| `ConnectionStrings:DefaultConnection` | MySQL local | Chuỗi kết nối MySQL |
| `Cors:Origins` | localhost:5173 | Web được gọi REST API |

File theo môi trường (giống MTS): `appsettings.json` (chung) → `appsettings.Development.json` (máy dev) → `appsettings.Production.json` (server thật). Môi trường chọn bằng `ASPNETCORE_ENVIRONMENT`.

Ghi đè không cần sửa file: biến môi trường `ServerPorts__TcpPort=7000` hoặc tham số `--ServerPorts:TcpPort=7000`.

**Không commit mật khẩu thật** vào `appsettings.Production.json`. Trên server thật đặt bằng biến môi trường `ConnectionStrings__DefaultConnection="..."`.

Log: console + `Logs/dreamcore-yyyyMMdd.log` (giữ 14 ngày) cạnh file DreamCore.dll.

## 3. MySQL

**Có Docker:** `./dev.sh db` là xong.

**MySQL cài sẵn:** tạo DB và user rồi sửa connection string nếu khác:

```sql
CREATE DATABASE dreamcore CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER 'dreamcore'@'%' IDENTIFIED BY 'dreamcore';
GRANT ALL ON dreamcore.* TO 'dreamcore'@'%';
```

Bảng được tạo tự động khi server khởi động (`Services/Startup.cs` gọi `Database.MigrateAsync()`).

Test trên MySQL thật (dùng DB riêng, test tạo tài khoản ngẫu nhiên):

```bash
DREAMCORE_TEST_MYSQL="Server=127.0.0.1;Port=3306;Database=dreamcore_test;User=dreamcore;Password=dreamcore;" ./dev.sh test
```

## 4. Unity

`./dev.sh unity` làm 4 việc (chạy lại bao nhiêu lần cũng được):

1. Build `Network.dll` từ mã nguồn `Library/Network` (bỏ thư mục `Extensions/MemoryPack`, giống DLL của MTS) bằng `tools/UnityDll/Network.Unity.csproj`, chép vào `Assets/Plugins`. DLL cũ (nếu khác) được lưu ở `_backup/`. **Library không bị sửa.**
2. Chép mã nguồn `Extensions/MemoryPack` còn thiếu vào `Assets/Scripts/Network/Extensions/MemoryPack` (file đã có thì giữ nguyên).
3. Nếu chỉ định project Unity khác `../Client`: chép các script mạng DreamCore còn thiếu sang.
4. Thêm `Assets/packages.config` + `NuGet.config` (MemoryPack 1.21.4) và NuGetForUnity vào `Packages/manifest.json`.

> Lưu ý: `Network.dll` mà có sẵn `Network.Extensions.MemoryPack` (build thẳng từ Library) **và** mã nguồn `Extensions/MemoryPack` trong Assets cùng lúc sẽ báo lỗi *"The call is ambiguous"*. Chạy `./dev.sh unity` để thay đúng DLL.

Cài NuGetForUnity bằng tay (nếu không muốn sửa manifest): tải `.unitypackage` ở https://github.com/GlitchEnzo/NuGetForUnity/releases, import, rồi **NuGet → Restore Packages**.

Đổi server cho bản build: sửa ServerConfig gắn vào ô *Release Server Config* (Editor luôn dùng *Development*).

Version gửi lên server: `apk_v{Application.version}` hoặc `ios_v{Application.version}` (Project Settings → Player → Version). Nhớ thêm vào `Network:AcceptVersions` của Production khi phát hành.

## 5. Deploy lên server Linux

```bash
cd Server/DreamCore
./build.sh                         # → bin/Publish
# chép bin/Publish lên server, rồi:
ASPNETCORE_ENVIRONMENT=Production \
ConnectionStrings__DefaultConnection="Server=...;Database=dreamcore;User=...;Password=...;" \
dotnet DreamCore.dll
```

Server cần .NET 10 Runtime (ASP.NET Core). Mở cổng TCP 6790 (và 9490 nếu dùng REST). Chạy nền bằng systemd hoặc Docker tuỳ team.

## 6. Dùng core cho dự án mới

1. Copy cả thư mục `DreamCore` (Library + Server + Client), đổi tên tuỳ ý. Giữ nguyên cấu trúc 3 thư mục con.
2. Đổi cổng trong `appsettings.json` và `ServerConfig` nếu chạy nhiều game trên 1 máy.
3. Xoá phần ví dụ không cần (ChatHandler, LobbyState, NetworkDemo) hoặc giữ làm mẫu.
4. Tạo lại migration nếu đổi Models: xoá thư mục `Migrations/`, chạy `./dev.sh migration InitialCreate`.

## 7. Lỗi thường gặp

| Lỗi | Cách sửa |
|---|---|
| `dev.sh check`: không thấy Library | Đặt đúng `DreamCore/{Library, Server, Client}` |
| Server: `Unable to connect to any of the specified MySQL hosts` | Chưa bật MySQL: `./dev.sh db`, hoặc dùng `./dev.sh server` (RAM) |
| Unity: `The call is ambiguous ... MemRead` | Network.dll có sẵn MemoryPack extensions → `./dev.sh unity` |
| Unity: `The type or namespace name 'MemoryPack' could not be found` | NuGetForUnity chưa tải: **NuGet → Restore Packages** |
| Unity: CheckVersion "Phiên bản không hợp lệ" | Thêm `apk_v<version>` vào `Network:AcceptVersions` (hoặc để rỗng khi dev) |
| `MemoryPackSerializationException` | Model 2 phía lệch (thiếu/thừa/đảo thứ tự property). Console Unity có in payload base64 để soi |
| Kết nối bị ngắt sau 5 giây | Client không gửi Connect/Reconnect (UnauthenticatedClient chặn kết nối rác) |
| Cổng 6790/9490 bị chiếm | Đổi trong `appsettings.json` (+ ServerConfig bên Unity) |
