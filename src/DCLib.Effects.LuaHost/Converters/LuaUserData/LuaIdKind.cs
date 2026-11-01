namespace DCLib.Effects.LuaHost.Converters;

/// <summary>Which engine ID a Lua-side ID refers to. All of them are Guids in the engine.</summary>
internal enum LuaIdKind : byte
{
    Ability,
    Card,
    Character,
}