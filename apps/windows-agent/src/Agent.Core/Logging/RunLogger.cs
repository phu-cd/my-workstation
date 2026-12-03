using System.Text.RegularExpressions;

namespace MyWorkstation.Agent.Core.Logging;

public interface IRunLogger
{
    void Info(string message);
    void Warn(string message);
    void Error(string message);
}

public sealed class NullRunLogger : IRunLogger
{
    public void Info(string message) { }
    public void Warn(string message) { }
    public void Error(string message) { }
}

public sealed class MemoryRunLogger : IRunLogger
{
    public List<string> Lines { get; } = [];
    public void Info(string m) => Lines.Add("INFO  " + Redactor.Redact(m));
    public void Warn(string m) => Lines.Add("WARN  " + Redactor.Redact(m));
    public void Error(string m) => Lines.Add("ERROR " + Redactor.Redact(m));
}

/// <summary>Removes secrets and personal paths before anything is written to a log (spec §7.7, §14.3).</summary>
public static partial class Redactor
{
    [GeneratedRegex(@"(?i)\b(password|passwd|pwd|token|access_token|refresh_token|api[_-]?key|secret|cookie|authorization)\b\s*[:=]\s*(""[^""]*""|'[^']*'|\S+)")]
    private static partial Regex SecretKv();
    [GeneratedRegex(@"(?i)\bBearer\s+[A-Za-z0-9._~+/=-]{8,}")]
    private static partial Regex Bearer();
    [GeneratedRegex(@"(?i)([A-Z]:\\Users\\)[^\\\s""']+")]
    private static partial Regex WinUserPath();
    [GeneratedRegex(@"(/home/|/Users/)[^/\s""']+")]
    private static partial Regex NixUserPath();

    public static string Redact(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        s = Bearer().Replace(s, "Bearer ***");
        s = SecretKv().Replace(s, m => $"{m.Groups[1].Value}=***");
        s = WinUserPath().Replace(s, "$1<user>");
        s = NixUserPath().Replace(s, "$1<user>");
        var user = Environment.UserName;
        if (!string.IsNullOrWhiteSpace(user) && user.Length >= 3) s = s.Replace(user, "<user>", StringComparison.OrdinalIgnoreCase);
        return s;
    }
}
