using System.IO.Compression;
using System.Net;
using System.Text.Json;
using System.Xml.Linq;
using MegabitSoft.Articles;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace MegabitSoft.Tests;

public sealed class BlogTests : IDisposable
{
    private readonly DirectoryInfo checkout = Directory.CreateTempSubdirectory("MegabitBlog-");
    private readonly WebApplicationFactory<BlogPost> factory;
    private readonly HttpClient client;
    private string Runtime(string name) => Path.Combine(checkout.FullName, "runtime", name);

    public BlogTests()
    {
        checkout.CreateSubdirectory("runtime");
        checkout.CreateSubdirectory("news/update/img");
        File.WriteAllText(Path.Combine(checkout.FullName, "news/update/img/cover.svg"), "<svg/>");
        Publish("A release");
        factory = new WebApplicationFactory<BlogPost>().WithWebHostBuilder(builder => builder
            .UseContentRoot(Path.GetFullPath("../../../..", AppContext.BaseDirectory))
            .UseSetting("Blog:LocalPath", checkout.FullName)
            .UseSetting("Blog:RuntimeVersionPoll", "00:00:00")
            .UseSetting("Blog:RuntimeRefreshSecret", "test-secret"));
        client = factory.CreateClient(new() { AllowAutoRedirect = false });
    }

    [Fact]
    public async Task IndexFiltersPinnedStoriesAndUsesTheArticleLinkText()
    {
        var index = await client.GetStringAsync("/blog");
        Assert.Contains("A release", index);
        Assert.Contains("Company history", index);
        Assert.True(index.IndexOf("A release", StringComparison.Ordinal) < index.IndexOf("Company history", StringComparison.Ordinal));
        var filtered = await client.GetStringAsync("/blog?category=Products&q=RELEASE");
        Assert.Contains("Read the update", filtered);
        Assert.Contains("noindex,follow", filtered);
        Assert.DoesNotContain("Company history", filtered);
        Assert.Contains("No stories match", await client.GetStringAsync("/blog?category=Products&q=history"));
    }

    [Fact]
    public async Task ArticleRendersMarkdownAndUsesLocalImagesWithPublicMetadata()
    {
        var page = await client.GetStringAsync("/blog/releases/update");
        Assert.DoesNotContain("Duplicate title", page);
        Assert.Contains("https://megabitsoft.com/blog/releases/update", page);
        Assert.Contains("https://raw.githubusercontent.com/stsrki/MegabitSoft.Articles/master/news/update/img/cover.svg", page);
        Assert.Contains("src=\"/article-images/news/update/img/cover.svg\"", page);
        Assert.Equal("<svg/>", await client.GetStringAsync("/article-images/news/update/img/cover.svg"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/article-images/runtime/index.json")).StatusCode);
        Assert.Contains("mui-lead", page);
        Assert.Contains("id=\"details\"", page);
        Assert.Contains("href=\"/portfolio#abp\"", page);
        foreach (var tag in new[] { "strong", "em", "blockquote", "ul", "ol", "table", "th", "td", "pre", "code", "del" })
            Assert.Contains($"<{tag}", page);
        Assert.Contains("www.youtube-nocookie.com/embed/abcdefghijk", page);
        Assert.DoesNotContain("href=\"javascript:", page);
        Assert.DoesNotContain("<script>alert", page);
    }

    [Fact]
    public async Task NewsRedirectsAndBothXmlDocumentsContainTheBlogUrl()
    {
        var redirect = await client.GetAsync("/news/releases/update");
        Assert.Equal(HttpStatusCode.MovedPermanently, redirect.StatusCode);
        Assert.Equal("/blog/releases/update", redirect.Headers.Location?.OriginalString);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/blog/unknown")).StatusCode);

        const string url = "https://megabitsoft.com/blog/releases/update";
        var feed = XDocument.Parse(await client.GetStringAsync("/feed.rss"));
        Assert.Contains(feed.Descendants("item"), item => item.Element("link")?.Value == url);
        var map = XDocument.Parse(await client.GetStringAsync("/sitemap.xml"));
        Assert.Contains(map.Descendants(map.Root!.Name.Namespace + "loc"), location => location.Value == url);
    }

    [Fact]
    public async Task RefreshRequiresTheSecretAndRetainsTheLastGoodSnapshotOnFailure()
    {
        Assert.Contains("A release", await client.GetStringAsync("/blog"));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/blog/refresh", null)).StatusCode);
        client.DefaultRequestHeaders.Add("X-Refresh-Secret", "test-secret");
        Publish("A new version");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/api/blog/refresh", null)).StatusCode);
        Assert.Contains("A new version", await client.GetStringAsync("/blog"));
        File.WriteAllText(Runtime("index.json"), "{}");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.PostAsync("/api/blog/refresh", null)).StatusCode);
        Assert.Contains("A new version", await client.GetStringAsync("/blog"));
    }

    private void Publish(string title)
    {
        var generatedAt = DateTimeOffset.UtcNow;
        const string commit = "abc";
        object[] items =
        [
            new { dir = "blog/history", permalink = "/blog/history", title = "Company history", postedOn = "2026-03-01" },
            new { dir = "news/update", permalink = "/news/releases/update", title, postedOn = "2026-02-01",
                pinned = true, category = "Products", imageUrl = "img/cover.svg" }
        ];
        File.WriteAllText(Runtime("version.json"), JsonSerializer.Serialize(new { generatedAt, commit }));
        File.WriteAllText(Runtime("index.json"), JsonSerializer.Serialize(new { generatedAt, commit, version = 1, count = items.Length, items }));
        using var archive = new ZipArchive(File.Create(Runtime("posts.zip")), ZipArchiveMode.Create);
        using (var history = new StreamWriter(archive.CreateEntry("blog/history/post.md").Open()))
            history.WriteLine("---\ntitle: Company history\n---\n\nOur story.");
        using var update = new StreamWriter(archive.CreateEntry("news/update/post.md").Open());
        update.WriteLine("""
            ---
            canonical: /news/releases/update
            link-text: Read the update
            ---

            # Duplicate title

            A **bold** *introduction* and ~~old~~ [link](/portfolio#abp).

            ## Details

            > A quotation

            - Item

            1. First

            | Item | Count |
            | --- | ---: |
            | A | 1 |

            ```cs
            var example = 1;
            ```

            {% youtube abcdefghijk %}

            [unsafe](javascript:alert) <script>alert(1)</script>
            """);
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
        checkout.Delete(recursive: true);
    }
}
