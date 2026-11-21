namespace DCLib.Effects.LuaHost.Functions.Group;

using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

/// <summary>
/// A group of ids of one kind (cards or characters), for example the <c>CardGroup</c> a script gets from
/// <c>handler:GetDigivolutionCards()</c>.
/// </summary>
/// <remarks>
/// A group is an ordinary Lua table: the ids sit in its array part, so <c>#g</c> and <c>ipairs(g)</c> work, and Lua's
/// garbage collector owns it. A hidden <c>__group</c> field records the kind, and a shared metatable whose
/// <c>__index</c> is the <c>CardGroup</c> / <c>CharacterGroup</c> method table lets scripts call <c>g:Method()</c>.
/// All the logic is here in C#, on plain <see cref="List{T}"/>s of engine ids, so ids compare by value. No Lua source is involved.
/// Insertion order is kept and duplicates are ignored. Filters are pure queries and run synchronously.
/// </remarks>
/// <typeparam name="TId">The engine id held by the group.</typeparam>
internal sealed class LuaGroup<TId>(
    ILuaState state,
    ILuaConverter<TId> idConverter,
    ILuaConverter<int> intConverter,
    ILuaConverter<string> stringConverter,
    string kind)
    where TId : struct, IEquatable<TId>
{
    private const string KindField = "__group";

    private LuaTable? metatable;

    /// <summary>Call once, after the method table named after the kind has been registered on the state.</summary>
    public void Initialize()
    {
        if (metatable is not null)
        {
            throw new InvalidOperationException($"The {kind} metatable has already been initialized.");
        }

        var methods = state[kind];
        if (methods.Type is not LuaValueType.Table)
        {
            throw new InvalidOperationException($"The Lua global '{kind}' must be registered as a table before groups are created.");
        }

        var created = state.CreateTable();
        created["__index"] = methods;
        metatable = created;
    }

    // Engine side -------------------------------------------------------------

    /// <summary>Creates a group holding <paramref name="items"/>, ignoring duplicates.</summary>
    public LuaValue Create(IEnumerable<TId> items)
    {
        var mt = metatable
            ?? throw new InvalidOperationException($"The {kind} metatable is not initialized. Was Initialize called?");
        var distinct = new List<TId>();
        foreach (var item in items)
        {
            if (!distinct.Contains(item))
            {
                distinct.Add(item);
            }
        }

        var table = state.CreateTable();
        table[KindField] = stringConverter.ConvertToScript(kind);
        Write(table, distinct);

        state.Push(table);
        try
        {
            state.SetMetatable(-1, mt);
        }
        finally
        {
            state.Pop(1);
        }

        return table;
    }

    /// <summary>Whether <paramref name="value"/> is a group of this kind (an empty group of the other kind is not).</summary>
    public bool IsGroup(LuaValue value)
    {
        if (value.Type is not LuaValueType.Table)
        {
            return false;
        }

        var marker = value.Read<LuaTable>()[KindField];
        return marker.Type is LuaValueType.String && stringConverter.ConvertToEngine(marker) == kind;
    }

    /// <summary>Reads the ids of a group, in order.</summary>
    /// <exception cref="InvalidLuaDataTypeException{T}">The value is not a group of this kind.</exception>
    public List<TId> Read(LuaValue value)
    {
        if (!IsGroup(value))
        {
            throw new InvalidLuaDataTypeException<IReadOnlyList<TId>>(value);
        }

        var table = value.Read<LuaTable>();
        var count = table.Length;
        var items = new List<TId>(count);
        for (var index = 1; index <= count; index++)
        {
            items.Add(idConverter.ConvertToEngine(table[index]));
        }

        return items;
    }

    // Lua side (registered on the CardGroup / CharacterGroup tables) ---------------

    public LuaValue CreateGroup(LuaFuncArguments args)
    {
        _ = args;
        return Create([]);
    }

    /// <summary>CardGroup.New(id, id, ...)</summary>
    public LuaValue New(LuaFuncArguments args)
    {
        var items = new List<TId>(args.Length);
        for (var index = 0; index < args.Length; index++)
        {
            items.Add(idConverter.ConvertToEngine(args[index]));
        }

        return Create(items);
    }

    public LuaValue Is(LuaFuncArguments args) => IsGroup(Arg(args, 0));

    public LuaValue GetCount(LuaFuncArguments args) => intConverter.ConvertToScript(Read(Arg(args, 0)).Count);

    public LuaValue IsContains(LuaFuncArguments args) =>
        Read(Arg(args, 0)).Contains(idConverter.ConvertToEngine(Arg(args, 1)));

    /// <summary>true if added, false if it was already present.</summary>
    public LuaValue AddCard(LuaFuncArguments args)
    {
        var items = Read(Arg(args, 0));
        var id = idConverter.ConvertToEngine(Arg(args, 1));
        if (items.Contains(id))
        {
            return false;
        }

        items.Add(id);
        Write(Arg(args, 0).Read<LuaTable>(), items);
        return true;
    }

    /// <summary>true if removed, false if it was not present.</summary>
    public LuaValue RemoveCard(LuaFuncArguments args)
    {
        var items = Read(Arg(args, 0));
        if (!items.Remove(idConverter.ConvertToEngine(Arg(args, 1))))
        {
            return false;
        }

        Write(Arg(args, 0).Read<LuaTable>(), items);
        return true;
    }

    /// <summary>Adds the other group's items. Returns the first group, for chaining.</summary>
    public LuaValue Merge(LuaFuncArguments args)
    {
        var items = Read(Arg(args, 0));
        foreach (var other in Read(Arg(args, 1)).Where(other => !items.Contains(other)))
        {
            items.Add(other);
        }

        Write(Arg(args, 0).Read<LuaTable>(), items);
        return Arg(args, 0);
    }

    /// <summary>Removes the other group's items. Returns the first group, for chaining.</summary>
    public LuaValue Sub(LuaFuncArguments args)
    {
        var items = Read(Arg(args, 0));
        var removed = Read(Arg(args, 1));
        items.RemoveAll(removed.Contains);
        Write(Arg(args, 0).Read<LuaTable>(), items);
        return Arg(args, 0);
    }

    public LuaValue Clone(LuaFuncArguments args) => Create(Read(Arg(args, 0)));

    public LuaValue Clear(LuaFuncArguments args)
    {
        Read(Arg(args, 0)); // validates the group
        Write(Arg(args, 0).Read<LuaTable>(), []);
        return LuaValue.Nil;
    }

    /// <summary>A plain, independent array of the ids, safe to walk while changing the group.</summary>
    public LuaValue ToTable(LuaFuncArguments args)
    {
        var table = state.CreateTable();
        Write(table, Read(Arg(args, 0)));
        return table;
    }

    /// <summary>g:Filter(filter, exclude, ...) -> a new group of the ids for which filter(id, ...) is truthy.</summary>
    public LuaValue Filter(LuaFuncArguments args) =>
        Create(Matching(args, filterIndex: 1, excludeIndex: 2, extrasIndex: 3));

    public LuaValue FilterCount(LuaFuncArguments args) =>
        intConverter.ConvertToScript(Matching(args, filterIndex: 1, excludeIndex: 2, extrasIndex: 3).Count);

    /// <summary>g:IsExists(filter, count, exclude, ...) -> true when at least <c>count</c> (default 1) ids match.</summary>
    public LuaValue IsExists(LuaFuncArguments args)
    {
        var countArgument = Arg(args, 2);
        var required = countArgument.Type is LuaValueType.Nil ? 1 : intConverter.ConvertToEngine(countArgument);
        return Matching(args, filterIndex: 1, excludeIndex: 3, extrasIndex: 4).Count >= required;
    }

    // Helpers -----------------------------------------------------------------

    private List<TId> Matching(LuaFuncArguments args, int filterIndex, int excludeIndex, int extrasIndex)
    {
        var items = Read(Arg(args, 0));

        var filter = Arg(args, filterIndex);
        var predicate = filter.Type switch
        {
            LuaValueType.Nil => null,
            LuaValueType.Function => filter.Read<LuaFunction>(),
            _ => throw new InvalidLuaDataTypeException<LuaFunction>(filter),
        };

        var exclude = Arg(args, excludeIndex);
        TId? excluded = exclude.Type is LuaValueType.Nil ? null : idConverter.ConvertToEngine(exclude);

        var extras = new LuaValue[Math.Max(0, args.Length - extrasIndex)];
        for (var index = 0; index < extras.Length; index++)
        {
            extras[index] = args[extrasIndex + index];
        }

        var matches = new List<TId>();
        foreach (var item in items)
        {
            if (excluded is { } skipped && skipped.Equals(item))
            {
                continue;
            }

            if (predicate is null || IsTruthy(predicate, item, extras))
            {
                matches.Add(item);
            }
        }

        return matches;
    }

    private bool IsTruthy(LuaFunction predicate, TId item, LuaValue[] extras)
    {
        var arguments = new LuaValue[extras.Length + 1];
        arguments[0] = idConverter.ConvertToScript(item);
        Array.Copy(extras, 0, arguments, 1, extras.Length);

        var result = predicate.Invoke(arguments);
        if (result.Length == 0 || result[0].Type is LuaValueType.Nil)
        {
            return false;
        }

        // Lua truthiness: only nil and false are false (0 and "" are true).
        return result[0].Type is not LuaValueType.Boolean || result[0].Read<bool>();
    }

    private void Write(LuaTable table, IReadOnlyList<TId> items)
    {
        var previousCount = table.Length;
        for (var index = 0; index < items.Count; index++)
        {
            table[index + 1] = idConverter.ConvertToScript(items[index]);
        }

        for (var index = items.Count + 1; index <= previousCount; index++)
        {
            table[index] = LuaValue.Nil;
        }
    }

    // LuaFuncArguments throws past its length, so a missing trailing argument reads as nil.
    private static LuaValue Arg(LuaFuncArguments args, int index) => index < args.Length ? args[index] : LuaValue.Nil;
}
