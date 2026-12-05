namespace MyWorkstation.Agent.Core.Prerequisites;

/// <summary>Where winget.exe may live right after a fresh App Installer install, before PATH/alias refresh reaches this process.</summary>
public static class WinGetLocator
{
    public static IReadOnlyList<string> Candidates(string? localAppData, string? installLocation = null)
    {
        var list = new List<string> { "winget" };
        if (!string.IsNullOrWhiteSpace(localAppData)) list.Add(Path.Combine(localAppData, "Microsoft", "WindowsApps", "winget.exe"));
        if (!string.IsNullOrWhiteSpace(installLocation)) list.Add(Path.Combine(installLocation, "winget.exe"));
        return list;
    }

    /// <summary>"v1.12.350" → true; arbitrary text → false.</summary>
    public static bool LooksLikeVersion(string stdout, out string version)
    {
        version = stdout.Trim().Split('\n', '\r')[0].Trim();
        return version.Length is >= 2 and <= 40 && version[0] == 'v' && char.IsDigit(version[1]);
    }
}
