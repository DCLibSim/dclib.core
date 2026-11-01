namespace DCLib.Effects.LuaHost.Builder;

using NuLua;
using NuLua.Lua54;

/// <summary>
/// Collects scripts and table registrations and builds a configured Lua state in registration order.
/// </summary>
internal sealed class LuaStateBuilder
{
    private readonly IServiceProvider serviceProvider;
    private readonly List<Func<Lua54State, CancellationToken, ValueTask>> registrations = [];
    private readonly HashSet<string> tableNames = new(StringComparer.Ordinal);
    private readonly HashSet<LuaTableBuilder> registeredTables = [];

    public LuaStateBuilder(IServiceProvider serviceProvider)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        this.serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Creates and registers a table configuration with this state builder.
    /// The table is not added to a Lua state until <see cref="BuildAsync"/> is called.
    /// </summary>
    /// <param name="tableName">The global Lua table name.</param>
    /// <returns>A builder for configuring the Lua table.</returns>
    public LuaTableBuilder CreateTable(string tableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        EnsureTableNameAvailable(tableName);
        var table = new LuaTableBuilder(tableName, serviceProvider);
        AddTable(table);
        return table;
    }

    /// <summary>
    /// Adds a script to execute at this position in the build sequence.
    /// </summary>
    /// <param name="script">The Lua source to execute.</param>
    /// <returns>This state builder.</returns>
    public LuaStateBuilder AddScript(string script)
    {
        ArgumentNullException.ThrowIfNull(script);
        registrations.Add(async (state, cancellationToken) =>
            await state.DoStringAsync(script, cancellationToken: cancellationToken));
        return this;
    }

    /// <summary>
    /// Adds a previously created table configuration at this position in the build sequence.
    /// </summary>
    /// <param name="table">The table configuration to consume.</param>
    /// <returns>This state builder.</returns>
    public LuaStateBuilder AddTable(LuaTableBuilder table)
    {
        ArgumentNullException.ThrowIfNull(table);
        if (registeredTables.Contains(table))
        {
            return this;
        }

        EnsureTableNameAvailable(table.TableName);
        registeredTables.Add(table);
        tableNames.Add(table.TableName);
        registrations.Add((state, _) =>
        {
            table.Register(state);
            return ValueTask.CompletedTask;
        });
        return this;
    }

    /// <summary>
    /// Creates the Lua state and executes all scripts and table registrations in the order added.
    /// </summary>
    /// <returns>The configured Lua state.</returns>
    public async ValueTask<Lua54State> BuildAsync(CancellationToken cancellationToken = default)
    {
        var state = Lua54State.Create();
        try
        {
            state.OpenLibraries();
            foreach (var registration in registrations)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await registration(state, cancellationToken);
            }

            return state;
        }
        catch
        {
            state.Dispose();
            throw;
        }
    }

    private void EnsureTableNameAvailable(string tableName)
    {
        if (tableNames.Contains(tableName))
        {
            throw new InvalidOperationException($"A Lua table named '{tableName}' is already registered.");
        }
    }
}
