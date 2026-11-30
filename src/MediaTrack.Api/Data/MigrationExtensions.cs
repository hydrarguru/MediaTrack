using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Data;

public static class MigrationExtensions
{
    // shortcut: migrating at startup is only safe with a single API instance; move to a migration bundle before scaling out.
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();
    }
}
