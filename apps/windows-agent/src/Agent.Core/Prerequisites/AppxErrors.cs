using System.Globalization;
using System.Text.RegularExpressions;

namespace MyWorkstation.Agent.Core.Prerequisites;

public enum AppxErrorKind { None, AccessDenied, InUse, HigherVersionInstalled, DependencyProblem, SideloadingDisabled, DiskFull, ServiceProblem, Unknown }

public sealed record AppxResult(bool Ok, int? HResult, string? Message, AppxErrorKind Kind = AppxErrorKind.None)
{
    public static AppxResult Success() => new(true, null, null);
}

public static partial class AppxErrors
{
    [GeneratedRegex("0x[0-9A-Fa-f]{8}")] private static partial Regex HexRx();

    public static AppxErrorKind Classify(int? hresult, string? message)
    {
        var code = hresult;
        if (code is null or 0 && message is not null && HexRx().Match(message) is { Success: true } m)
            code = unchecked((int)uint.Parse(m.Value[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
        return code switch
        {
            unchecked((int)0x80070005) => AppxErrorKind.AccessDenied,
            unchecked((int)0x80073D02) => AppxErrorKind.InUse,
            unchecked((int)0x80073D06) => AppxErrorKind.HigherVersionInstalled,
            unchecked((int)0x80073CF3) or unchecked((int)0x80073CF1) or unchecked((int)0x80073CF9) => AppxErrorKind.DependencyProblem,
            unchecked((int)0x80073CFF) or unchecked((int)0x800B0109) => AppxErrorKind.SideloadingDisabled,
            unchecked((int)0x80070070) => AppxErrorKind.DiskFull,
            unchecked((int)0x80073D01) or unchecked((int)0x80073CF6) => AppxErrorKind.ServiceProblem,
            _ => AppxErrorKind.Unknown,
        };
    }

    public static string Describe(AppxErrorKind kind) => kind switch
    {
        AppxErrorKind.AccessDenied => "Windows từ chối quyền cài gói. Hãy chạy lại Agent bằng quyền quản trị (chuột phải → Run as administrator).",
        AppxErrorKind.InUse => "App Installer/WinGet đang được dùng. Hãy đóng các cửa sổ winget hoặc Microsoft Store rồi thử lại.",
        AppxErrorKind.HigherVersionInstalled => "Máy đã có phiên bản App Installer mới hơn.",
        AppxErrorKind.DependencyProblem => "Thiếu hoặc lỗi thư viện đi kèm (VCLibs/Windows App Runtime). Hãy cập nhật Windows rồi thử lại.",
        AppxErrorKind.SideloadingDisabled => "Windows đang chặn cài gói ứng dụng ngoài Store (chính sách tổ chức hoặc tắt 'Apps from anywhere/Sideload apps').",
        AppxErrorKind.DiskFull => "Hết dung lượng ổ đĩa.",
        AppxErrorKind.ServiceProblem => "Dịch vụ cài gói ứng dụng của Windows đang gặp sự cố. Khởi động lại máy rồi thử lại.",
        _ => "Windows báo lỗi khi cài gói.",
    };
}
