using System.Text.Json;
using System.Text.Json.Serialization;

namespace BatteryMonitor.Core;

/// <summary>The two tag formats accepted by release.yml. A final release sorts after every RC of that version.</summary>
public sealed record ReleaseVersion(Version Number, int? Rc) : IComparable<ReleaseVersion>
{
    public static ReleaseVersion? Parse(string? tag)
    {
        if (string.IsNullOrEmpty(tag))
            return null;

        var parts = tag.Split("-rc.", StringSplitOptions.None);
        if (parts.Length > 2 || !Version.TryParse(parts[0], out var number) ||
            number.Build < 0 || number.Revision >= 0 || number.ToString() != parts[0])
            return null;

        if (parts.Length == 1)
            return new(number, null);
        return int.TryParse(parts[1], out var rc) && rc >= 0 && rc.ToString() == parts[1] ? new(number, rc) : null;
    }

    public int CompareTo(ReleaseVersion? other)
    {
        if (other is null)
            return 1;
        int result = Number.CompareTo(other.Number);
        if (result != 0)
            return result;
        return Rc.HasValue == other.Rc.HasValue ? Nullable.Compare(Rc, other.Rc) : Rc.HasValue ? -1 : 1;
    }

    public override string ToString() => Rc is null ? Number.ToString() : $"{Number}-rc.{Rc}";
}

internal sealed record GitHubRelease(
    [property: JsonPropertyName("tag_name")] string? Tag,
    [property: JsonPropertyName("prerelease")] bool Prerelease,
    [property: JsonPropertyName("draft")] bool Draft);

[JsonSerializable(typeof(GitHubRelease[]))]
internal partial class ReleaseJson : JsonSerializerContext;

public sealed class ReleaseChecker(HttpClient http)
{
    public const string Repository = "https://github.com/asp2286/BatteryMonitor";
    private const string Endpoint = "https://api.github.com/repos/asp2286/BatteryMonitor/releases";

    public async Task<ReleaseVersion?> FindUpdateAsync(ReleaseVersion current, bool includeRc, CancellationToken token)
    {
        var best = current;
        // GitHub orders by creation time, which can differ from version order (e.g. a backport).
        for (int page = 1; ; page++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{Endpoint}?per_page=100&page={page}");
            request.Headers.UserAgent.ParseAdd("BatteryMonitor");
            using var response = await http.SendAsync(request, token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var bytes = await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false);
            var releases = JsonSerializer.Deserialize(bytes, ReleaseJson.Default.GitHubReleaseArray) ?? throw new JsonException();
            foreach (var release in releases)
            {
                if (release is null || release.Draft || ReleaseVersion.Parse(release.Tag) is not { } candidate)
                    continue;
                // Some early previews have a plain numeric tag. Do not offer these as stable.
                if (candidate.Rc is null ? release.Prerelease : !includeRc)
                    continue;
                if (candidate.CompareTo(best) > 0)
                    best = candidate;
            }
            if (releases.Length < 100)
                return best == current ? null : best;
        }
    }
}
