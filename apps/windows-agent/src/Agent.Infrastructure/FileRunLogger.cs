using MyWorkstation.Agent.Core.Logging;

namespace MyWorkstation.Agent.Infrastructure;

/// <summary>Append-only text log per run. Every line passes through <see cref="Redactor"/>.</summary>
public sealed class FileRunLogger : IRunLogger
{
    private readonly object _gate = new();
    public string Path { get; }
    public event Action<string>? Line;

    public FileRunLogger(string path)
    {
        Path = path;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
    }

    private void Write(string level, string msg)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} {level,-5} {Redactor.Redact(msg)}";
        lock (_gate) File.AppendAllText(Path, line + Environment.NewLine);
        Line?.Invoke(line);
    }

    public void Info(string m) => Write("INFO", m);
    public void Warn(string m) => Write("WARN", m);
    public void Error(string m) => Write("ERROR", m);
}
