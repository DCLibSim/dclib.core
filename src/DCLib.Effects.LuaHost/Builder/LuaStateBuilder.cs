namespace DCLib.Effects.LuaHost.Builder;

using NuLua;
using NuLua.Lua54;

/// <summary>
/// Collects scripts and table registrations and builds a configured Lua state in registration order.
/// </summary>
internal sealed class LuaStateBuilder<TLuaState> where TLuaState : ILuaState<TLuaState>
{
    private readonly IServiceProvider serviceProvider;
    private readonly Func<TLuaState> createStateFunc;
    private readonly List<Func<TLuaState, CancellationToken, ValueTask>> registrations = [];
    private readonly HashSet<string> tableNames = new(StringComparer.Ordinal);
    private readonly HashSet<LuaTableBuilder<TLuaState>> registeredTables = [];

    public LuaStateBuilder(IServiceProvider serviceProvider, Func<TLuaState> createStateFunc)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        this.serviceProvider = serviceProvider;
        this.createStateFunc = createStateFunc;
    }

    /// <summary>
    /// Creates and registers a table configuration with this state builder.
    /// The table is not added to a Lua state until <see cref="BuildAsync"/> is called.
    /// </summary>
    /// <param name="tableName">The global Lua table name.</param>
    /// <returns>A builder for configuring the Lua table.</returns>
    public LuaTableBuilder<TLuaState> CreateTable(string tableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        EnsureTableNameAvailable(tableName);
        var table = new LuaTableBuilder<TLuaState>(tableName, serviceProvider);
        AddTable(table);
        return table;
    }
    
    /// <summary>
    /// Adds or Replaces a new base-level function to the Lua State.
    /// </summary>
    /// <param name="functionName">The name of the function.</param>
    /// <param name="func">The delegate being executed.</param>
    public void AddFunction(string functionName, Func<(string Key, int)> func)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(functionName);
        ArgumentNullException.ThrowIfNull(func);
        registrations.Add((state, _) =>
        {
            state[functionName] = state.CreateFunction((luaState, _) =>
            {
                var (key, id) = func();
                luaState.Push(key);
                luaState.Push(id);
                return 2;
            });
            return ValueTask.CompletedTask;
        });
    }

    /// <summary>
    /// Adds a script to execute at this position in the build sequence.
    /// </summary>
    /// <param name="script">The Lua source to execute.</param>
    /// <returns>This state builder.</returns>
    public LuaStateBuilder<TLuaState> AddScript(string script)
    {
        ArgumentNullException.ThrowIfNull(script);
        registrations.Add((state, cancellationToken) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            state.DoString(script);
            return ValueTask.CompletedTask;
        });
        return this;
    }

    /// <summary>
    /// Adds an initializer at this position in the build sequence.
    /// </summary>
    /// <param name="initialize">The initializer to run with the built Lua state.</param>
    /// <returns>This state builder.</returns>
    public LuaStateBuilder<TLuaState> AddInitializer(Action<TLuaState> initialize)
    {
        ArgumentNullException.ThrowIfNull(initialize);
        registrations.Add((state, _) =>
        {
            initialize(state);
            return ValueTask.CompletedTask;
        });
        return this;
    }

    /// <summary>
    /// Adds a previously created table configuration at this position in the build sequence.
    /// </summary>
    /// <param name="table">The table configuration to consume.</param>
    /// <returns>This state builder.</returns>
    public LuaStateBuilder<TLuaState> AddTable(LuaTableBuilder<TLuaState> table)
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
    public async ValueTask<TLuaState> BuildAsync(CancellationToken cancellationToken = default)
    {
        var state = createStateFunc();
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
