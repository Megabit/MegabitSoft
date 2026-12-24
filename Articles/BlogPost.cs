using Markdig;
using Markdig.Extensions.Yaml;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace MegabitSoft.Articles;

public sealed record BlogPost(string Dir, string Permalink, string Title, string? Summary, DateOnly PostedOn,
    string? Category, string? AuthorName, string? ReadTime, bool Pinned)
{
    internal static readonly Uri Site = new("https://megabitsoft.com/");
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseYamlFrontMatter()
        .UsePipeTables()
        .UseGridTables()
        .UseEmphasisExtras()
        .UseAutoLinks()
        .UseAutoIdentifiers()
        .DisableHtml()
        .UseGenericAttributes()
        .Build();

    public string Slug => Permalink[6..].TrimEnd('/');
    public string Path => "/blog/" + Slug;
    public string? ImageUrl { get; set; }
    public string? ShareImage { get; private set; }
    public string? AuthorImage { get; set; }
    public string? ImageTitle { get; private set; }
    public string? LinkText { get; private set; }
    public string Canonical { get; private set; } = "";
    public MarkdownDocument Document { get; private set; } = null!;

    internal void Parse(string markdown, BlogSource source)
    {
        var document = Markdown.Parse(markdown, Pipeline);
        if (document.FirstOrDefault() is not YamlFrontMatterBlock header)
            throw new InvalidDataException($"Missing article metadata for {Dir}.");

        var metadata = header.Lines.ToString().Split('\n');
        string? Field(string name)
        {
            var line = metadata.FirstOrDefault(value => value.StartsWith(name + ":", StringComparison.Ordinal));
            var value = line?[(name.Length + 1)..].Trim().Trim('"', '\'');
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        var address = new Uri(Site, Path);
        var canonical = Field("canonical") ?? Path;
        if (canonical.StartsWith("/news/", StringComparison.OrdinalIgnoreCase))
            canonical = "/blog/" + canonical[6..];

        Canonical = Uri.TryCreate(address, canonical, out var url) && url.Scheme == "https" ? url.AbsoluteUri : address.AbsoluteUri;
        LinkText = Field("link-text");
        ImageTitle = Field("image-title");
        ShareImage = ImageAddress(source.Repository, ImageUrl);
        ImageUrl = ImageAddress(source.ImageRoot, ImageUrl);
        AuthorImage = ImageAddress(source.ImageRoot, AuthorImage);

        document.RemoveAt(0);
        if (document.FirstOrDefault() is HeadingBlock { Level: 1 })
            document.RemoveAt(0);

        foreach (var link in document.Descendants<LinkInline>())
        {
            if (link.IsImage)
                link.Url = ImageAddress(source.ImageRoot, link.Url);
            else if (!Uri.TryCreate(address, link.Url, out var target) || target.Scheme is not ("http" or "https" or "mailto"))
                link.Url = null;
            else
                link.Url = target.Host == address.Host && !target.AbsolutePath.StartsWith("//", StringComparison.Ordinal)
                    ? target.PathAndQuery + target.Fragment : target.AbsoluteUri;
        }

        foreach (var link in document.Descendants<AutolinkInline>().ToList())
        {
            if (!link.IsEmail && (!Uri.TryCreate(link.Url, UriKind.Absolute, out var target) || target.Scheme is not ("http" or "https" or "mailto")))
                link.ReplaceBy(new LiteralInline(link.Url));
        }

        Document = document;
    }

    private string? ImageAddress(Uri root, string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return null;

        if (!path.StartsWith('/'))
        {
            if (Uri.TryCreate(path, UriKind.Absolute, out var external))
                return external.Scheme == "https" ? external.AbsoluteUri : null;

            path = path.TrimStart('.', '/');
            path = path.StartsWith("img/", StringComparison.OrdinalIgnoreCase) ? $"{Dir}/{path}" : $"{Dir}/img/{path}";
        }

        if (!Uri.TryCreate(root, path.TrimStart('/'), out var image) || !root.IsBaseOf(image))
            return null;

        return image.Host == Site.Host ? image.PathAndQuery : image.AbsoluteUri;
    }
}
