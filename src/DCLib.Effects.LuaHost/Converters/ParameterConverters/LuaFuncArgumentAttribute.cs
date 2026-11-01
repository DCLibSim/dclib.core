namespace DCLib.Effects.LuaHost.Converters.ParameterConverters;

using TypeConverters;

/// <summary>Describes how a request-record constructor parameter is decoded from Lua function arguments.</summary>
[AttributeUsage(AttributeTargets.Parameter)]
internal sealed class LuaFuncArgumentAttribute(int index, Type? converterType = null) : Attribute
{
    /// <summary>The zero-based Lua function argument index.</summary>
    public int Index { get; } = index;

    /// <summary>
    /// The registered converter service type; defaults to <see cref="ILuaConverter{TEngine}"/> for the parameter type,
    /// or <see cref="ILuaConverter{TEngine}"/> of <see cref="int"/> for enum parameters.
    /// </summary>
    public Type? ConverterType { get; } = converterType;
}
