using MyWorkstation.Agent.Core.Profiles;

namespace MyWorkstation.Agent.Tests;

/// <summary>Shared fixtures (packages/profile-schema/examples) — the same files the JS/ajv validator is tested against (M1-I01, M1-I05).</summary>
public class ProfileValidatorTests
{
    public static TheoryData<string> Valid() => Files("valid");
    public static TheoryData<string> Invalid() => Files("invalid");

    private static TheoryData<string> Files(string dir)
    {
        var d = new TheoryData<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(Paths.Examples, dir), "*.json").Order()) d.Add(Path.GetFileName(f));
        return d;
    }

    [Theory, MemberData(nameof(Valid))]
    public void Valid_fixtures_load(string file)
    {
        var r = ProfileLoader.LoadFile(Path.Combine(Paths.Examples, "valid", file));
        Assert.True(r.Ok, string.Join("; ", r.Errors));
    }

    [Theory, MemberData(nameof(Invalid))]
    public void Invalid_fixtures_are_rejected_with_a_reason(string file)
    {
        var r = ProfileLoader.LoadFile(Path.Combine(Paths.Examples, "invalid", file));
        Assert.False(r.Ok);
        Assert.NotEmpty(r.Errors);
        Assert.All(r.Errors, e => Assert.False(string.IsNullOrWhiteSpace(e.Message)));
    }

    [Fact]
    public void Web_exported_profile_is_accepted_and_mapped()
    {
        var r = ProfileLoader.LoadFile(Path.Combine(Paths.Examples, "valid", "web-export-compat.json"));
        Assert.True(r.Ok, string.Join("; ", r.Errors));
        var p = r.Profile!;
        Assert.Equal("1.0", p.SchemaVersion);
        Assert.Equal("web-export-compat", p.ProfileId);
        Assert.Contains(p.Items, i => i.AppId == "7zip" && i.Install);
        Assert.Contains(p.Items, i => i.AppId == "ext-bitwarden" && i.ResourceType == "chrome_extension" && !i.Install);
    }

    [Fact]
    public void Unsupported_version_reports_field_and_reason()
    {
        var r = ProfileLoader.LoadFile(Path.Combine(Paths.Examples, "invalid", "unsupported-schema-version.json"));
        var e = Assert.Single(r.Errors);
        Assert.Equal("/schemaVersion", e.Path);
        Assert.Contains("2.0", e.Message);
    }

    [Fact]
    public void Executable_fields_are_called_out_explicitly()
    {
        var r = ProfileLoader.LoadFile(Path.Combine(Paths.Examples, "invalid", "item-installer-command.json"));
        Assert.Contains(r.Errors, e => e.Path == "/items/0/installerCommand" && e.Message.Contains("bị cấm"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("\"text\"")]
    [InlineData("{\"schemaVersion\":\"1.0\",\"schemaVersion\":\"1.0\"}")] // duplicate keys rejected
    [InlineData("{ /* comment */ \"schemaVersion\": \"1.0\" }")]
    public void Garbage_input_never_throws(string json)
    {
        var r = ProfileLoader.LoadText(json);
        Assert.False(r.Ok);
    }

    [Fact]
    public void Oversized_file_is_rejected()
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, new string(' ', (int)ProfileLoader.MaxFileBytes + 1));
        try { Assert.Contains("quá lớn", ProfileLoader.LoadFile(path).Errors[0].Message); }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Missing_file_is_reported()
    {
        Assert.False(ProfileLoader.LoadFile("/definitely/not/here.json").Ok);
    }

    [Fact]
    public void Too_many_items_is_rejected()
    {
        var items = string.Join(",", Enumerable.Range(0, 501).Select(i => $"{{\"appId\":\"app{i}\",\"resourceType\":\"desktop_app\",\"selected\":true,\"install\":false}}"));
        var json = $"{{\"schemaVersion\":\"1.0\",\"profileId\":\"big-one\",\"name\":\"Big\",\"createdAt\":\"2026-12-03T10:00:00Z\",\"updatedAt\":\"2026-12-03T10:00:00Z\",\"platform\":{{\"os\":\"windows\",\"architecture\":[\"x64\"]}},\"items\":[{items}]}}";
        Assert.Contains(ProfileLoader.LoadText(json).Errors, e => e.Path == "/items");
    }
}
