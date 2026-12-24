using Blazorise;
using Blazorise.Icons.Material;
using Blazorise.Material;
using MegabitSoft.Articles;
using MegabitSoft.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddBlazorise()
    .AddMaterialProviders()
    .AddMaterialIcons();
builder.Services.AddHttpClient("Blog", client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
    client.MaxResponseContentBufferSize = BlogSource.MaxBytes;
});
builder.Services.AddSingleton<BlogSource>();
builder.Services.AddSingleton<BlogProvider>();
builder.Services.AddHostedService(services => services.GetRequiredService<BlogProvider>());

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapBlogEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
