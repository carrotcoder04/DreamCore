#:property Nullable=disable
// Công cụ dev của DreamCore - chạy được trên Windows / macOS / Linux, chỉ cần .NET 10 SDK.
// Cách gọi:  ./dev.sh <lệnh>   (macOS/Linux)      dev <lệnh>   (Windows)
//            hoặc trực tiếp: dotnet run tools/dev.cs -- <lệnh>
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;

var root = FindRoot();                                                   // .../DreamCore/Server
var library = Path.GetFullPath(Path.Combine(root, "..", "Library"));      // .../DreamCore/Library
var clientDir = Path.GetFullPath(Path.Combine(root, "..", "Client"));     // .../DreamCore/Client
var command = args.Length > 0 ? args[0].ToLowerInvariant() : "help";

return command switch
{
    "check" => Check() ? 0 : 1,
    "setup" => Setup(),
    "server" => Server(args.Contains("--mysql")),
    "db" => Db(),
    "test" => Run("dotnet", "test DreamCore.slnx", root),
    "migration" => Migration(args.Length > 1 ? args[1] : null),
    "unity" => Unity(args.Skip(1).FirstOrDefault(a => !a.StartsWith("--")) ?? clientDir),
    _ => Help(),
};

int Help()
{
    Console.WriteLine("""
    DreamCore dev tool

      check                 Kiểm tra máy đã đủ công cụ chưa (.NET 10, thư mục Library, Docker/MySQL)
      setup                 check + build + chạy test. Chạy lệnh này đầu tiên sau khi lấy code về
      server                Chạy server, dữ liệu trong RAM (không cần MySQL) - profile DreamCore-RAM
      server --mysql        Chạy server với MySQL - profile DreamCore-Dev (tự migrate DB khi khởi động)
      db                    Bật MySQL bằng Docker (docker compose up -d)
      test                  Chạy toàn bộ test
      migration <Ten>       Tạo EF migration sau khi sửa Models/AppDbContext (dotnet ef migrations add)
      unity [thư-mục]       Chuẩn bị project Unity (mặc định ../Client): build Network.dll từ Library,
                            chép script mạng + cấu hình NuGet (MemoryPack). Chạy lại khi Library thay đổi.
    """);
    return 0;
}

bool Check()
{
    var ok = true;
    Step("Kiểm tra máy");

    var sdk = Capture("dotnet", "--version");
    if (sdk != null && int.TryParse(sdk.Split('.')[0], out var major) && major >= 10) Ok($".NET SDK {sdk}");
    else { Fail($".NET SDK 10 chưa cài (đang có: {sdk ?? "không có"}). Tải tại https://dotnet.microsoft.com/download"); ok = false; }

    if (File.Exists(Path.Combine(library, "Network", "Network", "Network.csproj"))) Ok($"Thư viện Library: {library}");
    else { Fail($"Không thấy {library}. Cấu trúc phải là DreamCore/{{Library, Server, Client}} (xem docs/BAT-DAU-NHANH.md)"); ok = false; }

    if (Capture("docker", "--version") is { } docker) Ok(docker);
    else Warn("Không có Docker - không sao, dùng 'server' (RAM) hoặc MySQL cài sẵn");

    if (CanConnect("127.0.0.1", 3306)) Ok("MySQL đang chạy ở 127.0.0.1:3306");
    else Warn("MySQL chưa chạy ở 127.0.0.1:3306 - chỉ cần khi chạy 'server --mysql'");

    return ok;
}

int Setup()
{
    if (!Check()) return 1;
    Step("Build");
    if (Run("dotnet", "build DreamCore.slnx", root) != 0) return 1;
    Step("Test");
    if (Run("dotnet", "test DreamCore.slnx --no-build", root) != 0) return 1;
    Step("XONG");
    Console.WriteLine("""
      Bước tiếp theo:
        1. Chạy server:            ./dev.sh server        (Windows: dev server)
        2. Chuẩn bị Unity (1 lần): ./dev.sh unity
        3. Mở thư mục Client bằng Unity, Play scene có NetworkManager + NetworkDemo
      Đọc thêm: docs/BAT-DAU-NHANH.md
    """);
    return 0;
}

int Server(bool mysql)
{
    Step(mysql ? "Chạy server (MySQL)" : "Chạy server (dữ liệu trong RAM, không cần MySQL)");
    // Dùng chung profile với IDE (DreamCore/Properties/launchSettings.json)
    var profile = mysql ? "DreamCore-Dev" : "DreamCore-RAM";
    return Run("dotnet", $"run --project DreamCore --launch-profile {profile}", root);
}

int Db()
{
    Step("Bật MySQL bằng Docker");
    return Run("docker", "compose up -d", root);
}

int Migration(string name)
{
    if (string.IsNullOrWhiteSpace(name))
    {
        Fail("Thiếu tên migration. Ví dụ: ./dev.sh migration AddGold");
        return 1;
    }
    if (Capture("dotnet", "ef --version") == null)
    {
        Step("Cài dotnet-ef (1 lần)");
        if (Run("dotnet", "tool install --global dotnet-ef --version 9.0.3", root) != 0) return 1;
    }
    Step($"Tạo migration {name}");
    return Run("dotnet", $"ef migrations add {name}", Path.Combine(root, "DreamCore"));
}

int Unity(string unityPath)
{
    var unity = Path.GetFullPath(unityPath);
    var assets = Path.Combine(unity, "Assets");
    Directory.CreateDirectory(assets);
    var isTemplateClient = string.Equals(unity.TrimEnd(Path.DirectorySeparatorChar), clientDir, StringComparison.OrdinalIgnoreCase);

    Step("1/4 Build Network.dll từ Library (bỏ Extensions/MemoryPack, giống MTS)");
    if (Run("dotnet", "build tools/UnityDll/Network.Unity.csproj -c Release", root) != 0) return 1;
    var built = Path.Combine(root, "tools", "UnityDll", "bin", "Release", "netstandard2.1", "Network.dll");
    var plugins = Path.Combine(assets, "Plugins");
    var target = Path.Combine(plugins, "Network.dll");
    Directory.CreateDirectory(plugins);
    if (File.Exists(target) && SameFile(target, built))
    {
        Ok("Assets/Plugins/Network.dll đã là bản mới nhất");
    }
    else
    {
        if (File.Exists(target))
        {
            var backup = Path.Combine(unity, "_backup", $"Network-{DateTime.Now:yyyyMMdd-HHmmss}.dll");
            Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
            File.Copy(target, backup);
            Ok($"Đã lưu DLL cũ vào {Path.GetRelativePath(unity, backup)}");
        }
        File.Copy(built, target, overwrite: true);
        Ok("Đã chép Assets/Plugins/Network.dll");
    }

    Step("2/4 Mã nguồn MemoryPack extensions (MemSend / MemRead / MemRequestWait)");
    var extTarget = Path.Combine(assets, "Scripts", "Network", "Extensions", "MemoryPack");
    var copied = CopyMissing(Path.Combine(library, "Network", "Network", "Extensions", "MemoryPack"), extTarget, "*.cs");
    Ok(copied > 0 ? $"Đã thêm {copied} file vào Assets/Scripts/Network/Extensions/MemoryPack" : "Đã có đủ (giữ nguyên bản đang dùng)");

    Step("3/4 Script mạng DreamCore (NetworkManager, Client, ClientState, Core, Models)");
    if (isTemplateClient)
    {
        Ok("Đây là thư mục Client của template, script đã có sẵn");
    }
    else
    {
        var n = CopyMissing(Path.Combine(clientDir, "Assets", "Scripts", "Network"), Path.Combine(assets, "Scripts", "Network"), "*.cs", recursive: true);
        Ok($"Đã thêm {n} file (file đã tồn tại thì giữ nguyên)");
    }

    Step("4/4 MemoryPack cho Unity (NuGetForUnity)");
    foreach (var file in new[] { "packages.config", "NuGet.config" })
    {
        var dst = Path.Combine(assets, file);
        if (!File.Exists(dst) && !isTemplateClient) File.Copy(Path.Combine(clientDir, "Assets", file), dst);
    }
    Ok("Assets/packages.config + NuGet.config: MemoryPack 1.21.4");
    var hasNuGetForUnity = Directory.Exists(Path.Combine(assets, "NuGet"));
    var manifestPath = Path.Combine(unity, "Packages", "manifest.json");
    if (!hasNuGetForUnity && File.Exists(manifestPath))
    {
        var manifest = JsonNode.Parse(File.ReadAllText(manifestPath))!.AsObject();
        var deps = manifest["dependencies"]?.AsObject() ?? new JsonObject();
        manifest["dependencies"] = deps;
        if (deps["com.github-glitchenzo.nugetforunity"] == null)
        {
            deps["com.github-glitchenzo.nugetforunity"] = "https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity";
            File.WriteAllText(manifestPath, manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
        }
        Ok("Đã thêm NuGetForUnity vào Packages/manifest.json - Unity sẽ tự tải MemoryPack khi mở project");
    }
    else if (hasNuGetForUnity)
    {
        Ok("Project đã có NuGetForUnity");
    }
    else
    {
        // Project chưa mở bằng Unity lần nào: tạo manifest mặc định (giống project 3D mới) + NuGetForUnity.
        var deps = new JsonObject
        {
            ["com.github-glitchenzo.nugetforunity"] = "https://github.com/GlitchEnzo/NuGetForUnity.git?path=/src/NuGetForUnity",
            ["com.unity.ugui"] = "1.0.0",
        };
        foreach (var module in new[]
                 {
                     "ai", "androidjni", "animation", "assetbundle", "audio", "cloth", "director", "imageconversion", "imgui",
                     "jsonserialize", "particlesystem", "physics", "physics2d", "screencapture", "terrain", "terrainphysics",
                     "tilemap", "ui", "uielements", "umbra", "unityanalytics", "unitywebrequest", "unitywebrequestassetbundle",
                     "unitywebrequestaudio", "unitywebrequesttexture", "unitywebrequestwww", "vehicles", "video", "vr", "wind", "xr",
                 })
        {
            deps[$"com.unity.modules.{module}"] = "1.0.0";
        }
        Directory.CreateDirectory(Path.GetDirectoryName(manifestPath)!);
        File.WriteAllText(manifestPath, new JsonObject { ["dependencies"] = deps }.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine);
        Ok("Đã tạo Packages/manifest.json (mặc định + NuGetForUnity) - mở project bằng Unity, MemoryPack sẽ tự tải");
    }

    Step("XONG - mở/quay lại Unity. Nếu MemoryPack chưa có: menu NuGet > Restore Packages");
    return 0;
}

// ---------- helpers ----------
static int CopyMissing(string from, string to, string pattern, bool recursive = false)
{
    if (!Directory.Exists(from)) return 0;
    var count = 0;
    foreach (var file in Directory.EnumerateFiles(from, pattern, recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly))
    {
        var dst = Path.Combine(to, Path.GetRelativePath(from, file));
        if (File.Exists(dst)) continue;
        Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
        File.Copy(file, dst);
        count++;
    }
    return count;
}

static bool SameFile(string a, string b)
{
    return File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b));
}

static string FindRoot()
{
    var dir = new DirectoryInfo(Environment.CurrentDirectory);
    while (dir != null && !dir.GetFiles("*.slnx").Any()) dir = dir.Parent;
    return dir?.FullName ?? throw new InvalidOperationException("Hãy chạy lệnh trong thư mục Server (nơi có file DreamCore.slnx)");
}

static int Run(string file, string arguments, string cwd)
{
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine($"> {file} {arguments}");
    Console.ResetColor();
    try
    {
        using var p = Process.Start(new ProcessStartInfo(file, arguments) { WorkingDirectory = cwd, UseShellExecute = false })!;
        p.WaitForExit();
        return p.ExitCode;
    }
    catch (Exception ex)
    {
        Fail($"Không chạy được '{file}': {ex.Message}");
        return 1;
    }
}

static string Capture(string file, string arguments)
{
    try
    {
        using var p = Process.Start(new ProcessStartInfo(file, arguments) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false })!;
        var output = p.StandardOutput.ReadToEnd().Trim();
        p.WaitForExit();
        return p.ExitCode == 0 ? output : null;
    }
    catch
    {
        return null;
    }
}

static bool CanConnect(string host, int port)
{
    try
    {
        using var c = new TcpClient();
        return c.ConnectAsync(host, port).Wait(500) && c.Connected;
    }
    catch
    {
        return false;
    }
}

static void Step(string text) { Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine($"\n== {text}"); Console.ResetColor(); }
static void Ok(string text) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine($"  [OK]   {text}"); Console.ResetColor(); }
static void Warn(string text) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine($"  [!]    {text}"); Console.ResetColor(); }
static void Fail(string text) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine($"  [LỖI]  {text}"); Console.ResetColor(); }
