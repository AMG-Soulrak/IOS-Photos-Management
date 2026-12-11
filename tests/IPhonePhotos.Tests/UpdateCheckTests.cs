using System.Net;
using System.Net.Http;
using IPhonePhotos.Core;
using Xunit;

namespace IPhonePhotos.Tests;

public class UpdateCheckTests
{
    private sealed class Fake(HttpStatusCode code, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(code) { Content = new StringContent(body) });
    }

    [Theory]
    [InlineData("v1.8.0", true)]
    [InlineData("1.7.1", true)]
    [InlineData("v1.7.0", false)]
    [InlineData("v1.6.9", false)]
    [InlineData("nada", false)]
    public void Compares_release_tags_with_the_running_version(string tag, bool newer)
        => Assert.Equal(newer, UpdateCheck.IsNewer(tag, new Version(1, 7, 0)));

    [Fact]
    public async Task Reads_the_latest_release_and_reports_failures_without_throwing()
    {
        var ok = await UpdateCheck.CheckAsync(new Version(1, 7, 0), default, new Fake(HttpStatusCode.OK, "{\"tag_name\":\"v1.8.0\",\"html_url\":\"https://x/r\"}"));
        Assert.True(ok.Ok && ok.Newer);
        Assert.Equal("https://x/r", ok.PageUrl);

        var notFound = await UpdateCheck.CheckAsync(new Version(1, 7, 0), default, new Fake(HttpStatusCode.NotFound, ""));
        Assert.False(notFound.Ok);

        var broken = await UpdateCheck.CheckAsync(new Version(1, 7, 0), default, new Fake(HttpStatusCode.OK, "no es json"));
        Assert.False(broken.Ok);
    }
}
