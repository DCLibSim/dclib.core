namespace DCLib.Effects.LuaHost.Converters.TypeConverters.LuaUserData;

/// <summary>
/// The one unmanaged struct used as userdata for every ID. Unmanaged is required for userdata,
/// and Guid + byte qualifies (no references).
/// </summary>
internal readonly record struct LuaId(LuaIdKind Kind, Guid Value);