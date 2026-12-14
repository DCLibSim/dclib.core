namespace DCLib.Effects.LuaHost.Converters.TypeConverters.LuaUserData;

using Exceptions;
using NuLua;

/// <summary>Attaches the method table for an ID kind to existing Lua userdata.</summary>
internal sealed class LuaIdFactory(ILuaState state)
{
    private static readonly (LuaIdKind Kind, string TableName)[] IdTables =
    [
        (LuaIdKind.Ability, "Ability"),
        (LuaIdKind.Card, "Card"),
        (LuaIdKind.Character, "Character"),
    ];

    private Dictionary<LuaIdKind, LuaTable>? metatables;

    /// <summary>Attaches the metatable for <paramref name="kind"/> to the supplied userdata.</summary>
    /// <param name="kind">The ID kind whose global table supplies methods.</param>
    /// <param name="userData">The userdata created by the ID converter.</param>
    /// <returns>The same userdata with its metatable attached.</returns>
    public LuaValue Attach(LuaIdKind kind, LuaValue userData)
    {
        if (userData.Type is not LuaValueType.UserData)
        {
            throw new InvalidLuaDataTypeException<LuaIdKind>(userData);
        }

        var idMetatables = metatables
            ?? throw new MissingLuaFieldException("ID metatables must be initialized while building the Lua state.");
        if (!idMetatables.TryGetValue(kind, out var metatable))
        {
            throw new InvalidLuaDataTypeException<LuaIdKind>(userData);
        }

        state.Push(userData);
        try
        {
            state.SetMetatable(-1, metatable);
        }
        finally
        {
            state.Pop(1);
        }

        return userData;
    }

    /// <summary>Creates the cached per-kind metatables after the Lua method tables have been registered.</summary>
    public void Initialize()
    {
        if (metatables is not null)
        {
            throw new InvalidOperationException("ID metatables have already been initialized.");
        }

        metatables = CreateMetatables();
    }

    /// <summary>
    /// Gives IDs <c>==</c> and <c>tostring</c>. Every conversion makes a new userdata, so without them two IDs for the same thing never compare
    /// equal and cannot be used as table keys (via <c>tostring</c>). Call after <see cref="Initialize"/>, with the state being built.
    /// </summary>
    /// <param name="luaState">The state to create the metamethods on.</param>
    public void AddMetamethods<TState>(ILuaState<TState> luaState)
        where TState : ILuaState<TState>
    {
        var idMetatables = metatables
            ?? throw new MissingLuaFieldException("ID metatables must be initialized before metamethods are added.");
        foreach (var metatable in idMetatables.Values)
        {
            metatable["__eq"] = luaState.CreateFunction((functionState, args) =>
            {
                functionState.Push(args[0].Type is LuaValueType.UserData && args[1].Type is LuaValueType.UserData
                    && args[0].Read<LuaId>() == args[1].Read<LuaId>());
                return 1;
            });
            metatable["__tostring"] = luaState.CreateFunction((functionState, args) =>
            {
                var id = args[0].Read<LuaId>();
                functionState.Push($"{id.Kind}:{id.Value}");
                return 1;
            });
        }
    }

    private Dictionary<LuaIdKind, LuaTable> CreateMetatables()
    {
        var result = new Dictionary<LuaIdKind, LuaTable>();
        try
        {
            foreach (var (kind, tableName) in IdTables)
            {
                var methods = state[tableName];
                if (methods.Type is not LuaValueType.Table)
                {
                    throw new InvalidOperationException(
                        $"The Lua global '{tableName}' must be registered as a table before converting an ID.");
                }

                var metatable = state.CreateTable();
                result.Add(kind, metatable);
                metatable["__index"] = methods;
            }

            return result;
        }
        catch
        {
            foreach (var metatable in result.Values)
            {
                metatable.Dispose();
            }

            throw;
        }
    }
}
