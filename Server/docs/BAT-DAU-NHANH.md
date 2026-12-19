# Bắt đầu nhanh (10 phút)

Core này làm theo đúng khuôn của **MTS-Server** và client Unity **MTS**, chỉ khác: mọi gói tin dùng **MemoryPack** (`MemSend` / `MemRead` / `MemRequestWait`).

## 1. Cấu trúc thư mục (bắt buộc)

```
DreamCore/
├── Library/      ← thư viện mạng có sẵn (Network, NetworkServer). KHÔNG sửa.
├── Server/       ← server .NET 10 (thư mục này)
└── Client/       ← project Unity (Assets/Scripts/Network...)
```

Server tham chiếu `../Library` giống MTS (`MTS.slnx` → `../../../Library`). Đặt sai chỗ thì `./dev.sh check` sẽ báo.

## 2. Cài 1 lần

| Cần | Ghi chú |
|---|---|
| .NET SDK 10 | https://dotnet.microsoft.com/download |
| Unity 2022.3+ | |
| Docker Desktop *(không bắt buộc)* | để chạy MySQL. Không có thì dùng chế độ RAM |

## 3. Chạy server

```bash
cd DreamCore/Server
./dev.sh setup        # Windows: dev setup   → kiểm tra máy + build + chạy 12 test
./dev.sh server       # chạy server, dữ liệu trong RAM (không cần MySQL)
```

Thấy dòng `TCP server is running on port 6790` là xong. Swagger: http://localhost:9490

Muốn dùng MySQL:

```bash
./dev.sh db              # bật MySQL bằng Docker (user/pass: dreamcore/dreamcore)
./dev.sh server --mysql  # server tự tạo bảng (EF migration) khi khởi động
```

Dùng Rider / Visual Studio: mở `DreamCore.slnx`, chọn profile **DreamCore-RAM** hoặc **DreamCore-Dev** (MySQL), bấm Run.

## 4. Chạy client Unity

```bash
./dev.sh unity        # chuẩn bị ../Client: build Network.dll từ Library, thêm NuGetForUnity + MemoryPack
```

1. Unity Hub → **Add project from disk** → chọn `DreamCore/Client`.
2. Đợi NuGetForUnity tải MemoryPack (nếu chưa: menu **NuGet → Restore Packages**).
3. Chuột phải trong Project → **Create → Configs → ServerConfig**, tạo 1 file (Host `127.0.0.1`, Port `6790`).
4. Tạo scene, thêm GameObject `Network`, gắn 3 component: `NetworkManager`, `ReconnectManager`, `NetworkDemo`.
   - `NetworkManager`: kéo ServerConfig vào *Development Server Config* và *Release Server Config*, kéo ReconnectManager vào.
   - `ReconnectManager` và `NetworkDemo`: kéo các component tương ứng vào ô trống.
5. Bấm Play → **Kết nối server** → **Đăng ký** → **Đăng nhập** → **Vào game** → **Gửi chat**.

Mở 2 cửa sổ (build thêm 1 bản hoặc ParrelSync) để thấy chat qua lại. Tắt server rồi bật lại trong vòng 5 phút: client tự kết nối lại.

## 5. Tiếp theo

- Hiểu luồng chạy: [KIEN-TRUC.md](KIEN-TRUC.md)
- Thêm tính năng mới (có ví dụ đầy đủ server + Unity + test): [THEM-TINH-NANG.md](THEM-TINH-NANG.md)
- Cấu hình chi tiết, deploy, xử lý lỗi: [HUONG-DAN-SETUP.md](HUONG-DAN-SETUP.md)
