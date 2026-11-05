namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Effects.LuaHost.Functions.Group;
using NuLua;

/// <summary>
/// Converts between an engine list of ids and a Lua group (<c>CardGroup</c> or <c>CharacterGroup</c>, see <see cref="LuaGroup{TId}"/>).
/// </summary>
internal sealed class LuaGroupConverter<TId>(LuaGroup<TId> group) : ILuaConverter<IReadOnlyList<TId>>
    where TId : struct, IEquatable<TId>
{
    public IReadOnlyList<TId> ConvertToEngine(LuaValue source) => group.Read(source);

    public LuaValue ConvertToScript(IReadOnlyList<TId> target)
    {
        ArgumentNullException.ThrowIfNull(target);
        return group.Create(target);
    }
}
