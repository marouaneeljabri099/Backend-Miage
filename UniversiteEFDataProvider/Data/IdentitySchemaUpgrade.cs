using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace UniversiteEFDataProvider.Data;

public static class IdentitySchemaUpgrade
{
    // Évolution additive des bases du chapitre 6 déjà créées avec EnsureCreated.
    public static async Task PrepareAsync(UniversiteDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        var model = db.GetService<IDesignTimeModel>().Model;
        var operations = db.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel());
        var tables = operations.OfType<CreateTableOperation>().Where(t => IsIdentity(t.Name)).ToArray();
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandText = db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
                ? "SELECT name FROM sqlite_master WHERE type = 'table'"
                : "SELECT table_name FROM information_schema.tables WHERE table_schema = DATABASE() AND table_type = 'BASE TABLE'";
            var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var rows = await command.ExecuteReaderAsync())
                while (await rows.ReadAsync()) existing.Add(rows.GetString(0));
            if (tables.All(t => existing.Contains(t.Name))) return;
            if (tables.Any(t => existing.Contains(t.Name)))
                throw new InvalidOperationException("Schéma Identity partiel : aucune table n'a été modifiée.");
            var additions = operations.Where(o => o switch
            {
                CreateTableOperation t => IsIdentity(t.Name),
                CreateIndexOperation i => IsIdentity(i.Table),
                AddForeignKeyOperation f => IsIdentity(f.Table),
                _ => false
            }).ToArray();
            foreach (var migration in db.GetService<IMigrationsSqlGenerator>().Generate(additions, model))
                await db.Database.ExecuteSqlRawAsync(migration.CommandText);
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }

    private static bool IsIdentity(string table) => table.StartsWith("AspNet", StringComparison.OrdinalIgnoreCase);
}
