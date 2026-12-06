namespace DCLib.Core.Data.Sqlite.Connections;

using Microsoft.Data.Sqlite;

internal sealed class DCLibSqliteConnectionSession : IAsyncDisposable
{
    private readonly SqliteConnection connection;
    private readonly SemaphoreSlim operationGate = new(1, 1);
    private bool isDisposed;

    public DCLibSqliteConnectionSession(SqliteConnection connection)
    {
        this.connection = connection;
    }

    public async Task<TResult> ExecuteAsync<TResult>(
        Func<SqliteConnection, CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        await operationGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(isDisposed, this);
            return await operation(connection, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            operationGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await operationGate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (isDisposed)
            {
                return;
            }

            isDisposed = true;
            await connection.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            operationGate.Release();
        }
    }
}
