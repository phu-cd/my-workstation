namespace MyWorkstation.Agent.Core.Prerequisites;

/// <summary>Output of Get-AuthenticodeSignature for one package file.</summary>
public sealed record SignatureInfo(string Status, string Subject);

/// <summary>Decides whether a downloaded package is genuinely signed by Microsoft. Strict on purpose.</summary>
public static class SignatureVerdict
{
    public static bool IsTrustedMicrosoft(SignatureInfo s, out string reason)
    {
        if (!string.Equals(s.Status, "Valid", StringComparison.Ordinal))
        {
            reason = $"Chữ ký số không hợp lệ (trạng thái: {s.Status}).";
            return false;
        }
        var rdns = ParseSubject(s.Subject);
        if (rdns.GetValueOrDefault("CN") != "Microsoft Corporation" || rdns.GetValueOrDefault("O") != "Microsoft Corporation")
        {
            reason = $"Gói không được ký bởi Microsoft Corporation (người ký: {s.Subject}).";
            return false;
        }
        reason = "";
        return true;
    }

    /// <summary>Parses an X.500 subject ("CN=..., O=...") honouring quoted values. Keys are upper-cased; first value wins.</summary>
    public static Dictionary<string, string> ParseSubject(string subject)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var i = 0;
        while (i < subject.Length)
        {
            while (i < subject.Length && (subject[i] == ' ' || subject[i] == ',')) i++;
            var eq = subject.IndexOf('=', i);
            if (eq < 0) break;
            var key = subject[i..eq].Trim().ToUpperInvariant();
            i = eq + 1;
            string value;
            if (i < subject.Length && subject[i] == '"')
            {
                var end = subject.IndexOf('"', i + 1);
                if (end < 0) end = subject.Length;
                value = subject[(i + 1)..end];
                i = Math.Min(subject.Length, end + 1);
            }
            else
            {
                var end = subject.IndexOf(',', i);
                if (end < 0) end = subject.Length;
                value = subject[i..end].Trim();
                i = end;
            }
            result.TryAdd(key, value);
        }
        return result;
    }
}
