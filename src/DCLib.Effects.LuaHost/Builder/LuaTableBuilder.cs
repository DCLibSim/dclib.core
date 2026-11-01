namespace DCLib.Effects.LuaHost.Builder;

using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// Describes a Lua table and the functions to register when its state is built.
/// </summary>
internal sealed class LuaTableBuilder
{
    private readonly IServiceProvider serviceProvider;
    private readonly List<Action<Lua54State, LuaTable>> functionRegistrations = [];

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
    /// <param name="constructorArguments">Arguments supplied when creating the function implementation.</param>
    /// <returns>This table builder.</returns>
    public LuaTableBuilder CreateFunction<TFunction, TRequest>(
        string name,
        params object[] constructorArguments)
        where TFunction : class, ILuaFunction<TRequest>
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var capturedArguments = constructorArguments.ToArray();
        functionRegistrations.Add((state, table) =>
        {
            var function = ActivatorUtilities.CreateInstance<TFunction>(serviceProvider, capturedArguments);
            table[name] = state.CreateFunction((luaState, args) =>
            {
                luaState.Push(function.Handle(function.Decode(args)));
                return 1;
            });
        });

        return this;
    }

    internal void Register(Lua54State state)
    {
        var table = state.CreateTable();
        foreach (var registerFunction in functionRegistrations)
        {
            registerFunction(state, table);
        }

        state[TableName] = table;
    }
}
