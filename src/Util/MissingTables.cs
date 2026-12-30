using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;

namespace sodoff.Util;

// EnsureCreated() does nothing when the database already exists, so tables added in newer versions
// have to be created separately. Existing tables are never changed (new columns are not handled).
public static class MissingTables {
    public static void Create(DbContext ctx) {
        IModel model = ctx.GetService<IDesignTimeModel>().Model;
        var all = ctx.GetService<IMigrationsModelDiffer>().GetDifferences(null, model.GetRelationalModel());

        HashSet<string> missing = all.OfType<CreateTableOperation>()
            .Select(t => t.Name)
            .Where(name => !Exists(ctx, name))
            .ToHashSet();
        if (missing.Count == 0)
            return;

        Console.WriteLine($"Adding new tables to the database: {string.Join(", ", missing)}");
        List<MigrationOperation> operations = all.Where(o =>
            (o is CreateTableOperation t && missing.Contains(t.Name)) ||
            (o is CreateIndexOperation i && missing.Contains(i.Table))
        ).ToList();
        var commands = ctx.GetService<IMigrationsSqlGenerator>().Generate(operations, model);
        ctx.GetService<IMigrationCommandExecutor>().ExecuteNonQuery(commands, ctx.GetService<IRelationalConnection>());
    }

    private static bool Exists(DbContext ctx, string table) {
        DbConnection connection = ctx.Database.GetDbConnection();
        bool wasClosed = connection.State != ConnectionState.Open;
        if (wasClosed)
            connection.Open();
        try {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = $"SELECT 1 FROM {ctx.GetService<ISqlGenerationHelper>().DelimitIdentifier(table)} WHERE 1 = 0";
            command.ExecuteScalar();
            return true;
        } catch (DbException) {
            return false;
        } finally {
            if (wasClosed)
                connection.Close();
        }
    }
}
