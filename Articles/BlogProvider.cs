using System.IO.Compression;
using System.Text.Json;

namespace MegabitSoft.Articles;

internal sealed class BlogProvider(BlogSource source, IConfiguration configuration, ILogger<BlogProvider> logger) : BackgroundService
{
    private sealed record Revision(string Commit, DateTimeOffset GeneratedAt);
    private sealed record BlogIndex(int Version, string Commit, DateTimeOffset GeneratedAt, int Count, BlogPost[] Items);

    private readonly TaskCompletionSource initialized = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly SemaphoreSlim refresh = new(1, 1);
    private volatile BlogPost[]? posts;
    private Revision? revision;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = configuration.GetValue("Blog:RuntimeVersionPoll", TimeSpan.FromMinutes(10));
        do
        {
            await RefreshAsync(stoppingToken);
            initialized.TrySetResult();

            if (interval <= TimeSpan.Zero)
                return;

            var delay = posts == null && interval > TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : interval;
            await Task.Delay(delay, stoppingToken);
        } while (!stoppingToken.IsCancellationRequested);
    }

    public async Task<IReadOnlyList<BlogPost>?> GetPostsAsync(CancellationToken cancellation)
    {
        await initialized.Task.WaitAsync(cancellation);
        return posts;
    }

    public async Task<bool> RefreshAsync(CancellationToken cancellation, bool force = false)
    {
        await refresh.WaitAsync(cancellation);
        try
        {
            var query = force ? $"?refresh={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}" : "";
            var bytes = await source.ReadAsync("version.json", query, cancellation);
            var version = JsonSerializer.Deserialize<Revision>(bytes, JsonSerializerOptions.Web);
            if (version == null || version.GeneratedAt == default)
                throw new InvalidDataException("Missing blog revision.");

            if (!force && (version == revision || version.GeneratedAt < revision?.GeneratedAt))
                return true;

            // Readers keep the previous snapshot until every new article has parsed.
            posts = await LoadAsync(version, cancellation);
            revision = version;
            return true;
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            logger.LogWarning(error, "Could not refresh the Megabit blog. Keeping the last successful version.");
            return false;
        }
        finally
        {
            refresh.Release();
        }
    }

    private async Task<BlogPost[]> LoadAsync(Revision version, CancellationToken cancellation)
    {
        var query = $"?v={version.GeneratedAt.ToUnixTimeMilliseconds()}";
        var json = await source.ReadAsync("index.json", query, cancellation);
        var index = JsonSerializer.Deserialize<BlogIndex>(json, JsonSerializerOptions.Web);
        if (index is not { Version: 1, Items: not null } || index.Count != index.Items.Length
            || index.Commit != version.Commit || index.GeneratedAt != version.GeneratedAt)
            throw new InvalidDataException("The blog index does not match the published revision.");

        var bytes = await source.ReadAsync("posts.zip", query, cancellation);
        using var archive = new ZipArchive(new MemoryStream(bytes));
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long size = 0;
        foreach (var post in index.Items)
        {
            if (!(post.Permalink.StartsWith("/blog/", StringComparison.Ordinal) || post.Permalink.StartsWith("/news/", StringComparison.Ordinal))
                || post.Slug.Split('/').Any(part => string.IsNullOrWhiteSpace(part) || part is "." or "..")
                || post.Slug.IndexOfAny(['?', '#', '\\']) >= 0 || !paths.Add(post.Path)
                || string.IsNullOrWhiteSpace(post.Title) || post.PostedOn == default)
                throw new InvalidDataException($"Invalid or duplicate blog entry {post.Permalink}.");

            var entry = archive.GetEntry($"{post.Dir}/post.md") ?? throw new InvalidDataException($"Missing article {post.Dir}.");
            size += entry.Length;
            if (entry.Length > 1024 * 1024 || size > 32 * 1024 * 1024)
                throw new InvalidDataException("Blog archive exceeds the article size limit.");

            using var reader = new StreamReader(await entry.OpenAsync(cancellation));
            post.Parse(await reader.ReadToEndAsync(cancellation), source);
        }

        return index.Items.OrderByDescending(post => post.PostedOn).ToArray();
    }
}
