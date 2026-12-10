namespace DCLib.Effects.LuaHost.Builder;

using Microsoft.Extensions.DependencyInjection;
using NuLua;

/// <summary>
/// Describes a Lua table and the functions to register when its state is built.
/// </summary>
internal sealed class LuaTableBuilder<TLuaState> where TLuaState : ILuaState<TLuaState>
{
    private readonly IServiceProvider serviceProvider;
    private readonly List<Action<TLuaState, LuaTable>> functionRegistrations = [];

    internal LuaTableBuilder(string tableName, IServiceProvider serviceProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentNullException.ThrowIfNull(serviceProvider);
        TableName = tableName;
        this.serviceProvider = serviceProvider;
    }

    public string TableName { get; }

    /// <summary>
    /// Adds a function that will be created and registered when the Lua state is built.
    /// </summary>
    /// <typeparam name="TFunction">The function implementation type.</typeparam>
    /// <typeparam name="TRequest">The decoded request type.</typeparam>
    /// <param name="name">The Lua function name.</param>
    /// <returns>This table builder.</returns>
    public LuaTableBuilder<TLuaState> CreateFunction<TFunction, TRequest>(string name)
        where TFunction : class, ILuaFunction<TRequest>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        functionRegistrations.Add((state, table) =>
        {
            var function = serviceProvider.GetRequiredService<TFunction>();
            table[name] = state.CreateFunction((luaState, args) =>
            {
                luaState.Push(function.Handle(function.Decode(args)));
                return 1;
            });
        });

        return this;
    }

    /// <summary>
    /// Adds a function written as a lambda, for small functions that read their arguments directly and need no request type.
    /// </summary>
    /// <param name="name">The Lua function name.</param>
    /// <param name="handler">Reads the arguments and returns the single Lua value to give back.</param>
    /// <returns>This table builder.</returns>
    public LuaTableBuilder<TLuaState> CreateFunction(string name, Func<LuaFuncArguments, LuaValue> handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(handler);
        functionRegistrations.Add((state, table) => table[name] = state.CreateFunction((luaState, args) =>
        {
            luaState.Push(handler(args));
            return 1;
        }));

        return this;
    }

    /// <summary>
    /// Adds an asynchronous function that will be created and registered when the Lua state is built.
    /// A script calls it like any other function and is suspended until it completes.
    /// </summary>
    /// <typeparam name="TFunction">The function implementation type.</typeparam>
    /// <typeparam name="TRequest">The decoded request type.</typeparam>
    /// <param name="name">The Lua function name.</param>
    /// <returns>This table builder.</returns>
    public LuaTableBuilder<TLuaState> CreateAsyncFunction<TFunction, TRequest>(string name)
        where TFunction : class, IAsyncLuaFunction<TRequest>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        functionRegistrations.Add((state, table) =>
        {
            var function = serviceProvider.GetRequiredService<TFunction>();
            table[name] = state.CreateFunction(async (luaState, args, cancellationToken) =>
            {
                luaState.Push(await function.HandleAsync(function.Decode(args), cancellationToken));
                return 1;
            });
        });

        return this;
    }
    
    /// <summary>
    /// Adds a function that returns multiple Lua values when called.
    /// </summary>
    /// <typeparam name="TFunction">The function implementation type.</typeparam>
    /// <typeparam name="TRequest">The decoded request type.</typeparam>
    /// <param name="name">The Lua function name.</param>
    /// <returns>This table builder.</returns>
    public LuaTableBuilder<TLuaState> CreateTupleFunction<TFunction, TRequest>(string name)
        where TFunction : class, ILuaTupleFunction<TRequest>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        functionRegistrations.Add((state, table) =>
        {
            var function = serviceProvider.GetRequiredService<TFunction>();
            table[name] = state.CreateFunction((luaState, args) =>
            {
                var results = function.Handle(function.Decode(args));

                foreach (var result in results)
                {
                    luaState.Push(result);
                }

                return results.Length;
            });
        });

        return this;
    }

    internal void Register(TLuaState state)
    {
        var table = state.CreateTable();
        foreach (var registerFunction in functionRegistrations)
        {
            registerFunction(state, table);
        }

        state[TableName] = table;
    }
}
