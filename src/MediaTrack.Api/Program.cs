using MediaTrack.Api.Auth;
using MediaTrack.Api.Catalog;
using MediaTrack.Api.Data;
using MediaTrack.Api.Library;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"))
);
builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<User>().AddEntityFrameworkStores<AppDbContext>();
builder.Services.AddCatalogClients();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.MigrateDatabaseAsync();

app.MapHealthChecks("/health");
app.MapAuthEndpoints();
app.MapCatalogEndpoints();
app.MapLibraryEndpoints();
app.MapLogEndpoints();
app.MapEpisodeEndpoints();
app.MapHomeEndpoints();

await app.RunAsync();
