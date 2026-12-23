using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace StudentFeeLedger.Api.Data;

/// <summary>
/// Takes PostgreSQL row level locks. This is how the system stays correct when several
/// cashiers (or several application instances) work on the same student at the same time.
/// The lock order is always student -&gt; branch -&gt; payment, which keeps deadlocks impossible.
/// </summary>
public static class RowLocker
{
    public static async Task<bool> LockAsync(
        this DbContext db,
        string table,
        string column,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = $"SELECT 1 FROM {table} WHERE {column} = @id FOR UPDATE";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "id";
        parameter.Value = id;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null and not DBNull;
    }
}
