using Npgsql;

namespace StudentFeeLedger.Api.Tests;

public sealed class PostgresIntegrationTests
{
    [Fact]
    public async Task AdvisoryLockedCounterIsConcurrentAndTransactional()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("RUN_POSTGRES_INTEGRATION_TESTS"),
                "true",
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection") ??
            "Host=localhost;Port=5432;Database=student_fee_ledger;" +
            "Username=postgres;Password=not-used-for-local-model-tests";
        var table = $"\"IntegrationReceiptCounter_{Guid.NewGuid():N}\"";
        var key = $"student-fee-ledger:integration:{Guid.NewGuid():N}";

        await using var setup = new NpgsqlConnection(connectionString);
        await setup.OpenAsync();
        await using (var create = setup.CreateCommand())
        {
            create.CommandText =
                $"CREATE TABLE {table} (\"LastSerial\" integer NOT NULL)";
            await create.ExecuteNonQueryAsync();
        }
        await using (var seed = setup.CreateCommand())
        {
            seed.CommandText = $"INSERT INTO {table} VALUES (0)";
            await seed.ExecuteNonQueryAsync();
        }

        try
        {
            var serials = await Task.WhenAll(
                Enumerable.Range(0, 4).Select(_ =>
                    AllocateAsync(connectionString, table, key)));

            Assert.Equal(new[] { 1, 2, 3, 4 }, serials.OrderBy(x => x));

            await using var rollback = await setup.BeginTransactionAsync();
            await using (var lockCommand = setup.CreateCommand())
            {
                lockCommand.Transaction = rollback;
                lockCommand.CommandText =
                    "SELECT pg_advisory_xact_lock(hashtext('student-fee-ledger:rollback-test'))";
                await lockCommand.ExecuteNonQueryAsync();
            }
            await using (var increment = setup.CreateCommand())
            {
                increment.Transaction = rollback;
                increment.CommandText =
                    $"UPDATE {table} SET \"LastSerial\" = \"LastSerial\" + 1";
                await increment.ExecuteNonQueryAsync();
            }
            await rollback.RollbackAsync();

            await using var value = setup.CreateCommand();
            value.CommandText = $"SELECT \"LastSerial\" FROM {table}";
            Assert.Equal(4, (int)(await value.ExecuteScalarAsync())!);
        }
        finally
        {
            await using var drop = setup.CreateCommand();
            drop.CommandText = $"DROP TABLE IF EXISTS {table}";
            await drop.ExecuteNonQueryAsync();
        }
    }

    private static async Task<int> AllocateAsync(
        string connectionString,
        string table,
        string key)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var lockCommand = connection.CreateCommand())
        {
            lockCommand.Transaction = transaction;
            lockCommand.CommandText =
                $"SELECT pg_advisory_xact_lock(hashtext('{key}'))";
            await lockCommand.ExecuteNonQueryAsync();
        }

        await using var increment = connection.CreateCommand();
        increment.Transaction = transaction;
        increment.CommandText =
            $"UPDATE {table} SET \"LastSerial\" = \"LastSerial\" + 1 " +
            "RETURNING \"LastSerial\"";
        var serial = (int)(await increment.ExecuteScalarAsync())!;
        await transaction.CommitAsync();
        return serial;
    }
}
