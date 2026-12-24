using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace MegabitSoft.Articles;

internal sealed class BlogSource
{
    internal const int MaxBytes = 16 * 1024 * 1024;
    private const string ImagePrefix = "/article-images";
    private readonly IHttpClientFactory clients;
    private readonly string? localPath;
    public Uri Repository { get; }
    public Uri ImageRoot { get; }

    public BlogSource(IHttpClientFactory clients, IConfiguration config, IWebHostEnvironment environment)
    {
        this.clients = clients;
        Repository = new Uri(config["Blog:BaseAddress"]!);
        if (environment.IsDevelopment() && config["Blog:LocalPath"] is { Length: > 0 } path)
        {
            var checkout = Path.GetFullPath(path, environment.ContentRootPath);
            if (Directory.Exists(checkout))
                localPath = checkout;
        }

        ImageRoot = localPath == null ? Repository : new Uri(BlogPost.Site, ImagePrefix + "/");
    }

    public async Task<byte[]> ReadAsync(string file, string query, CancellationToken cancellation)
    {
        if (localPath != null)
        {
            var path = Path.Combine(localPath, "runtime", file);
            if (new FileInfo(path).Length > MaxBytes)
                throw new InvalidDataException($"Blog file {file} exceeds the size limit.");

            return await File.ReadAllBytesAsync(path, cancellation);
        }

        using var client = clients.CreateClient("Blog");
        // GetAsync buffers the response subject to MaxResponseContentBufferSize.
        using var response = await client.GetAsync(new Uri(Repository, $"runtime/{file}{query}"), cancellation);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellation);
    }

    public void MapImages(WebApplication app)
    {
        if (localPath == null)
            return;

        var imageTypes = new FileExtensionContentTypeProvider().Mappings
            .Where(mapping => mapping.Value.StartsWith("image/", StringComparison.Ordinal))
            .ToDictionary(StringComparer.OrdinalIgnoreCase);
        var images = new FileExtensionContentTypeProvider(imageTypes);

        // Only expose article images, never the runtime archive or checkout metadata.
        foreach (var section in new[] { "assets", "blog", "news" })
        {
            var directory = Path.Combine(localPath, section);
            if (!Directory.Exists(directory))
                continue;

            var files = new PhysicalFileProvider(directory);
            app.Lifetime.ApplicationStopped.Register(files.Dispose);
            app.UseStaticFiles(new StaticFileOptions
            {
                RequestPath = $"{ImagePrefix}/{section}",
                FileProvider = files,
                ContentTypeProvider = images
            });
        }
    }
}
