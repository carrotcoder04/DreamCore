# DreamCore Server

Core client-server TCP tái sử dụng cho nhiều game. Theo đúng khuôn **MTS-Server** + client Unity **MTS**, gói tin dùng **MemoryPack**.

- Server: .NET 10, ASP.NET Core (HTTP + TCP chung process), Serilog, EF Core + MySQL (Pomelo)
- Mạng: `Library/Network` + `Library/NetworkServer` có sẵn (không sửa)
- Client: Unity (`../Client/Assets/Scripts/Network`)

```bash
./dev.sh setup     # kiểm tra máy + build + test
./dev.sh server    # chạy server (RAM). Thêm --mysql để dùng MySQL
./dev.sh unity     # chuẩn bị project Unity ../Client
```

| Tài liệu | Nội dung |
|---|---|
| [docs/BAT-DAU-NHANH.md](docs/BAT-DAU-NHANH.md) | Chạy được server + Unity trong 10 phút |
| [docs/KIEN-TRUC.md](docs/KIEN-TRUC.md) | Luồng kết nối, state, core handler, quy ước gói tin |
| [docs/THEM-TINH-NANG.md](docs/THEM-TINH-NANG.md) | Thêm tính năng mới: ví dụ đầy đủ server + Unity + test |
| [docs/HUONG-DAN-SETUP.md](docs/HUONG-DAN-SETUP.md) | Cấu hình, MySQL, Unity, deploy, lỗi thường gặp |

Gửi template cho người khác setup bằng AI: dùng prompt trong [../PROMPT-SETUP.md](../PROMPT-SETUP.md).
