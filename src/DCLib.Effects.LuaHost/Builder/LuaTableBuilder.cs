namespace DCLib.Effects.LuaHost.Builder;

using Microsoft.Extensions.DependencyInjection;
using NuLua;
using NuLua.Lua54;

/// <summary>
/// Creates a named Lua table and adds typed functions to it.
/// </summary>
internal sealed class LuaTableBuilder
{
    private readonly Lua54State state;
    private readonly IServiceProvider serviceProvider;

    public LuaTableBuilder(string tableName, Lua54State state, IServiceProvider serviceProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        TableName = tableName;
        this.state = state;
        this.serviceProvider = serviceProvider;
        Table = state.CreateTable();
        state[tableName] = Table;
    }

    internal LuaTableBuilder(
        string tableName,
        Lua54State state,
        IServiceProvider serviceProvider,
        LuaTable table)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        TableName = tableName;
        this.state = state;
        this.serviceProvider = serviceProvider;
        Table = table;
    }

    public LuaTable Table { get; }

    public string TableName { get; }

    public LuaTableBuilder CreateFunction<TFunction, TRequest>(string name, params object[] constructorArguments)
        where TFunction : class, ILuaFunction<TRequest>
    {
        var function = ActivatorUtilities.CreateInstance<TFunction>(serviceProvider, constructorArguments);
        Table[name] = state.CreateFunction((luaState, args) =>
        {
            luaState.Push(function.Handle(function.Decode(args)));
            return 1;
        });

        return this;
    }
}

internal static class LuaTableBuilderExtensions
{
    public static LuaTableBuilder CreateInstance(
        this Lua54State state,
        string tableName,
        IServiceProvider serviceProvider,
        LuaTable table) =>
        new(tableName, state, serviceProvider, table);
}
