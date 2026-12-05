namespace MyWorkstation.Agent.Core.Prerequisites;

public enum AgentMode { Gui, Check, InstallPrereqs, Help, Invalid }

/// <summary>Command line of MyWorkstation.Agent.exe. No arguments → GUI. A *.json argument pre-loads a profile in the GUI.</summary>
public sealed record AgentArgs(AgentMode Mode, bool Quiet, bool NoFallback, string? ProfilePath, string? Error)
{
    public static AgentArgs Parse(IEnumerable<string> args)
    {
        var mode = AgentMode.Gui; var quiet = false; var noFallback = false; string? profile = null; string? error = null;
        foreach (var a in args)
        {
            switch (a.ToLowerInvariant())
            {
                case "--check": mode = Merge(mode, AgentMode.Check, ref error); break;
                case "--install-prereqs": mode = Merge(mode, AgentMode.InstallPrereqs, ref error); break;
                case "--quiet" or "-q": quiet = true; break;
                case "--no-fallback": noFallback = true; break;
                case "--help" or "-h" or "/?": mode = AgentMode.Help; break;
                default:
                    if (a.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && profile is null) profile = a;
                    else error ??= $"Tham số không hợp lệ: {a}";
                    break;
            }
        }
        if (error is not null) mode = AgentMode.Invalid;
        return new(mode, quiet, noFallback, profile, error);
    }

    private static AgentMode Merge(AgentMode cur, AgentMode next, ref string? error)
    {
        if (cur is AgentMode.Check or AgentMode.InstallPrereqs && cur != next) error ??= "Chỉ dùng một trong --check hoặc --install-prereqs.";
        return next;
    }

    public bool IsHeadless => Mode is AgentMode.Check or AgentMode.InstallPrereqs or AgentMode.Help or AgentMode.Invalid;

    public const string Usage = """
        MyWorkstation.Agent.exe                         Mở giao diện (tự kiểm tra/cài WinGet trước)
        MyWorkstation.Agent.exe <profile.json>          Mở giao diện và nạp Profile
        MyWorkstation.Agent.exe --check [--quiet]       Chỉ kiểm tra WinGet (không cài). Mã thoát: 0 sẵn sàng, 10 cần cài, 3 không thể cài trên máy này
        MyWorkstation.Agent.exe --install-prereqs [--quiet] [--no-fallback]
                                                        Kiểm tra rồi cài App Installer/WinGet nếu thiếu. Mã thoát: 0 xong, 1 lỗi, 3 bị chặn, 4 cần quyền quản trị, 5 đã hủy
        Nhật ký: %LOCALAPPDATA%\MyWorkstation\setup\prereq-*.log, kết quả: last-prereq-result.json
        """;
}
