namespace MyWorkstation.Agent.Core.Models;

/// <summary>Profile Schema 1.0 — see packages/profile-schema/profile.schema.json.</summary>
public sealed record Profile(
    string SchemaVersion,
    string ProfileId,
    string Name,
    string? Description,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<string> Occupations,
    string? Tier,
    string Os,
    IReadOnlyList<string> Architecture,
    IReadOnlyList<ProfileItem> Items);

public sealed record ProfileItem(string AppId, string ResourceType, bool Selected, bool Install);

public sealed record ValidationError(string Path, string Message)
{
    public override string ToString() => string.IsNullOrEmpty(Path) ? Message : $"{Path}: {Message}";
}
