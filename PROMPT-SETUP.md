# Prompt setup cho AI (Claude Code...)

Mở Claude Code (hoặc AI agent khác) **ngay trong thư mục này** (thư mục có `Library/`, `Server/`, `Client/`),
sửa 2 đường dẫn ở đầu rồi dán toàn bộ đoạn dưới đây.

```
Thư mục hiện tại là template DreamCore (core TCP client-server, khuôn MTS, gói tin MemoryPack), có Library/, Server/, Client/.
KHÔNG dùng Docker. Đường dẫn của tôi:
- Thư mục Server đã tạo sẵn: <đường-dẫn>/MyGame/Server
- Project Unity có sẵn:      <đường-dẫn>/MyGame/Client

Hãy setup giúp tôi:
1. Đọc ./Server/README.md, ./Server/CLAUDE.md, ./Server/docs/BAT-DAU-NHANH.md và ./Server/docs/HUONG-DAN-SETUP.md.
2. Chép ./Server vào thư mục Server của tôi và chép ./Library thành MyGame/Library (ngang hàng với Server),
   giữ quyền chạy cho dev.sh, build.sh. KHÔNG sửa code Library.
3. Chép ./Client/Assets/Scripts/Network, ./Client/Assets/packages.config, ./Client/Assets/NuGet.config
   vào Assets của project Unity của tôi. File trùng tên thì báo tôi, đừng ghi đè.
4. cd vào thư mục Server của tôi: chạy ./dev.sh setup (build OK, 12 test qua; báo thiếu Docker thì bỏ qua),
   rồi ./dev.sh unity <đường-dẫn-project-Unity>.
5. Chạy thử ./dev.sh server (dữ liệu RAM, không cần MySQL).
6. MySQL cài thẳng trên máy: kiểm tra MySQL 8, chưa có thì hướng dẫn cài (macOS: brew install mysql && brew services start mysql;
   Windows: MySQL Installer). Tạo DB/user theo mục 3 của HUONG-DAN-SETUP.md, khác mặc định thì sửa
   ConnectionStrings:DefaultConnection trong Server/DreamCore/appsettings.Development.json.
   Chạy ./dev.sh server --mysql, log phải có "Applying 1 migration".
7. Hướng dẫn tôi dựng scene test trong Unity (NetworkManager + ReconnectManager + NetworkDemo + ServerConfig) theo mục 4 BAT-DAU-NHANH.md.
Sau mỗi bước báo kết quả. Lỗi thì tra "Lỗi thường gặp" trong HUONG-DAN-SETUP.md trước.
```

Yêu cầu máy: .NET SDK 10, Unity 2022.3+. MySQL chỉ cần khi chạy `server --mysql`.
