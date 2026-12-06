using Marmite.Api.Hosting;

var builder = WebApplication.CreateBuilder(args);

// Hébergeurs de type PaaS (Render, Heroku, Railway...) : le port est fourni par PORT.
if (Environment.GetEnvironmentVariable("PORT") is { Length: > 0 } port)
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Services.AddMarmiteApi(builder.Configuration);
builder.Services.AddMarmiteStorage(builder.Configuration);

var app = builder.Build();

app.UseMarmiteApi();

await app.InitializeMarmiteAsync();

app.Run();

// Nécessaire pour WebApplicationFactory<Program> dans les tests d'intégration.
public partial class Program;
