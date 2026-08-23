using CodeAtlas.Web.Components;
using CodeAtlas.Core.Services;
using CodeAtlas.Web.Services;
using System.Reflection;

var assemblyDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
var contentRootPath = string.IsNullOrWhiteSpace(assemblyDirectory) ? Directory.GetCurrentDirectory() : assemblyDirectory;
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = contentRootPath });
builder.Host.UseWindowsService(options => options.ServiceName = "CodeAtlas Web");

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddScoped<AnalyzerApplicationService>();
builder.Services.AddSingleton<LocalPathBrowserService>();
builder.Services.AddSingleton<SolutionProjectCatalog>();
builder.Services.AddSingleton<UserPreferencesService>();
builder.Services.AddSingleton<OutputDirectoryOpener>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

// This UI controls local files and must never accept a remote client.
app.Use(async (context, next) => {
    var remoteAddress = context.Connection.RemoteIpAddress;
    if (remoteAddress is not null && !System.Net.IPAddress.IsLoopback(remoteAddress)) {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsync("CodeAtlas.Web is available only from this computer.");
        return;
    }

    await next();
});

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
