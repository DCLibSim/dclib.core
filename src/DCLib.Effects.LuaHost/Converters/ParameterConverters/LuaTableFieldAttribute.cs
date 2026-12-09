namespace DCLib.Effects.LuaHost.Converters.ParameterConverters;

/// <summary>Describes how a request-record constructor parameter is decoded from a Lua table field.</summary>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property)]
internal sealed class LuaTableFieldAttribute(
    string key,
    Type? converterType = null,
    bool required = true) : Attribute
{
    /// <summary>The Lua table field name.</summary>
    public string Key { get; } = key;

    /// <summary>The registered converter service type; defaults to a converter inferred from the parameter type.</summary>
    public Type? ConverterType { get; } = converterType;

    /// <summary>Whether the table field must contain a non-nil value.</summary>
    public bool Required { get; set; } = required;
}
