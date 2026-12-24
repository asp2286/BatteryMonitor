using BatteryMonitor.Core;

namespace BatteryMonitor.Core.Tests;

public class ReleaseCheckerTests
{
    private sealed class Stub(params string[] pages) : HttpMessageHandler
    {
        private int _index;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Null(request.Headers.Authorization);
            Assert.NotEmpty(request.Headers.UserAgent);
            Assert.Equal($"https://api.github.com/repos/asp2286/BatteryMonitor/releases?per_page=100&page={_index + 1}",
                request.RequestUri!.AbsoluteUri);
            return Task.FromResult(new HttpResponseMessage { Content = new StringContent(pages[_index++]) });
        }
    }

    [Theory]
    [InlineData("0.2.0-rc.1", false, "0.2.0")]
    [InlineData("0.2.0-rc.1", true, "0.3.0-rc.10")]
    [InlineData("0.2.0", false, null)]
    [InlineData("0.3.0-rc.2", true, "0.3.0-rc.10")]
    [InlineData("0.3.0-rc.1", false, null)]
    [InlineData("0.3.0", true, null)]
    public async Task Chooses_highest_eligible_published_version(string current, bool rc, string? expected)
    {
        const string json = """
            [
              {"tag_name":"9.0.0","draft":true},
              {"tag_name":"0.3.0-rc.10","prerelease":true},
              {"tag_name":"0.3.0-rc.2","prerelease":true},
              {"tag_name":"0.2.0","prerelease":false},
              {"tag_name":"0.2.0-rc.20","prerelease":true},
              {"tag_name":"1.1.0","prerelease":true},
              {"tag_name":"1.2.0-beta.1"},
              {"tag_name":"0.1.0"}
            ]
            """;
        using var http = new HttpClient(new Stub(json));
        var result = await new ReleaseChecker(http).FindUpdateAsync(ReleaseVersion.Parse(current)!, rc, TestContext.Current.CancellationToken);
        Assert.Equal(expected, result?.ToString());
    }

    [Fact]
    public async Task Finds_stable_release_after_a_full_page_of_previews()
    {
        var firstPage = "[" + string.Join(",", Enumerable.Repeat("""{"tag_name":"3.0.0-rc.1","prerelease":true}""", 100)) + "]";
        using var http = new HttpClient(new Stub(firstPage, """[{"tag_name":"2.0.0"}]"""));
        var result = await new ReleaseChecker(http).FindUpdateAsync(ReleaseVersion.Parse("2.0.0-rc.9")!, false, TestContext.Current.CancellationToken);
        Assert.Equal("2.0.0", result?.ToString());
    }

    [Theory]
    [InlineData("1.1")]
    [InlineData("1.0.0.0")]
    [InlineData("1.0.0-rc.-1")]
    [InlineData("1.0.0-rc.01")]
    [InlineData("1.0.0-rc.2/../../test")]
    [InlineData("1.0.0+build")]
    [InlineData("v1.0.0")]
    [InlineData(null)]
    public void Rejects_tags_outside_the_release_workflow(string? tag) => Assert.Null(ReleaseVersion.Parse(tag));
}
