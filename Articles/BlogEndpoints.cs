using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace MegabitSoft.Articles;

internal static class BlogEndpoints
{
    public static void MapBlogEndpoints(this WebApplication app)
    {
        app.Services.GetRequiredService<BlogSource>().MapImages(app);
        app.MapPost("/api/blog/refresh", RefreshAsync);
        app.MapGet("/feed.rss", FeedAsync);
        app.MapGet("/sitemap.xml", SitemapAsync);
        app.MapGet("/news/{**path}", (string? path) => Results.LocalRedirect("/blog/" + path, permanent: true));
    }

    private static async Task<IResult> RefreshAsync(HttpRequest request, IConfiguration configuration, BlogProvider blog, CancellationToken cancellation)
    {
        var secret = configuration["Blog:RuntimeRefreshSecret"];
        if (string.IsNullOrWhiteSpace(secret))
            return Results.Problem(statusCode: StatusCodes.Status404NotFound);

        var supplied = request.Headers["X-Refresh-Secret"].ToString();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(supplied), Encoding.UTF8.GetBytes(secret)))
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized);

        return await blog.RefreshAsync(cancellation, force: true)
            ? Results.Ok(new { ok = true })
            : Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> FeedAsync(BlogProvider blog, CancellationToken cancellation)
    {
        var posts = await blog.GetPostsAsync(cancellation);
        if (posts == null)
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable);

        var feed = new XElement("rss", new XAttribute("version", "2.0"),
            new XElement("channel",
                new XElement("title", "Megabit blog"),
                new XElement("link", new Uri(BlogPost.Site, "/blog")),
                new XElement("description", "Stories from Megabit about Blazorise, Mink and Kasa."),
                new XElement("language", "en"),
                posts.Select(post => new XElement("item",
                    new XElement("title", post.Title),
                    new XElement("description", post.Summary),
                    new XElement("link", post.Canonical),
                    new XElement("guid", post.Canonical),
                    new XElement("pubDate", post.PostedOn.ToDateTime(TimeOnly.MinValue).ToString("R", CultureInfo.InvariantCulture))))));

        return Results.Text(feed.ToString(), "application/rss+xml", Encoding.UTF8);
    }

    private static async Task<IResult> SitemapAsync(BlogProvider blog, CancellationToken cancellation)
    {
        var posts = await blog.GetPostsAsync(cancellation);
        if (posts == null)
            return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable);

        string[] pages = ["/", "/services", "/portfolio", "/about", "/contact", "/blog", "/privacy", "/terms"];
        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var urls = pages.Select(path => new Uri(BlogPost.Site, path).AbsoluteUri)
            .Concat(posts.Select(post => post.Canonical).Where(url => BlogPost.Site.IsBaseOf(new Uri(url))));
        var sitemap = new XElement(ns + "urlset", urls.Distinct().Select(url => new XElement(ns + "url", new XElement(ns + "loc", url))));
        return Results.Text(sitemap.ToString(), "application/xml", Encoding.UTF8);
    }
}
