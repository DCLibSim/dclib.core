namespace DCLib.Effects.LuaHost.Converters;

[AttributeUsage(AttributeTargets.Property)]
internal sealed class LuaConverterAttribute(string fieldName, params Type[] converterTypes) : Attribute
{
    public string FieldName { get; } = fieldName;

    public Type[] ConverterTypes { get; } = converterTypes;
}
