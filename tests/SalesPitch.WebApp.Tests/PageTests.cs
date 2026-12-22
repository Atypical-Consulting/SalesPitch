using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace SalesPitch.WebApp.Tests;

public sealed partial class PageTests(PageTests.App app) : IClassFixture<PageTests.App>
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    // DaisyBlazor passes unknown parameters through as HTML attributes, so a wrong name compiles.
    [Theory]
    [InlineData("/")]
    [InlineData("/generate")]
    [InlineData("/generate-stream")]
    [InlineData("/demo")]
    [InlineData("/frameworks")]
    public async Task Page_leaks_no_component_parameter(string url)
    {
        string html = await app.CreateClient().GetStringAsync(url, Token);

        Assert.DoesNotMatch(CapitalisedAttribute(), html);
        Assert.DoesNotMatch(UnresolvedName(), html);
        Assert.DoesNotContain("mud-", html);
    }

    [Fact]
    public async Task Every_sidebar_link_answers()
    {
        HttpClient client = app.CreateClient();
        string[] links = [.. SidebarLink().Matches(await client.GetStringAsync("/", Token)).Select(match => WebUtility.HtmlDecode(match.Groups[1].Value)).Distinct()];

        Assert.Contains("/generate?framework=Pixar", links);
        foreach (string link in links)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(link, Token)).StatusCode);
        }
    }

    [Fact]
    public async Task Framework_link_selects_the_framework()
    {
        string html = await app.CreateClient().GetStringAsync("/generate?framework=Pixar", Token);

        Assert.Matches("<option[^>]*selected[^>]*>Pixar ", html);
    }

    [Fact]
    public async Task Stylesheet_carries_both_themes_and_the_utilities_the_pages_use()
    {
        string css = await app.CreateClient().GetStringAsync("/css/app.css", Token);

        Assert.Contains("salespitch-dark", css);
        Assert.Contains("#6366f1", css);
        Assert.Contains("#818cf8", css);
        Assert.Contains(".w-64", css);
    }

    [Fact]
    public async Task First_paint_uses_the_themes_of_the_app()
        => Assert.Contains("data-light=\"salespitch\" data-dark=\"salespitch-dark\"", await app.CreateClient().GetStringAsync("/", Token));

    [GeneratedRegex("""<[a-z][^<>]*?\s[A-Z]\w*="[^"]*"[^<>]*>""")]
    private static partial Regex CapitalisedAttribute();

    [GeneratedRegex(@"\b(Icons|Align)\.[A-Z]")]
    private static partial Regex UnresolvedName();

    [GeneratedRegex("href=\"(/[^\"/]*)\"")]
    private static partial Regex SidebarLink();

    public sealed class App : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
            => builder.UseSetting("OpenAIServiceOptions:ApiKey", "test");
    }
}
