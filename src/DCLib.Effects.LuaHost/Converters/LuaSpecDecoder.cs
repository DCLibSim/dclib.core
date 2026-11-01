namespace DCLib.Effects.LuaHost.Converters;

using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using NuLua;

internal static class LuaSpecDecoder
{
    public static TSpec Decode<TSpec>(
        LuaTable table,
        LuaConversionContext context)
    {
        var constructor = typeof(TSpec).GetConstructors(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(candidate => candidate.GetParameters().All(parameter =>
                parameter.Name is { } name
                && typeof(TSpec).GetProperty(
                    name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                is { } property
                && property.GetCustomAttribute<LuaConverterAttribute>() is not null));
        var arguments = constructor.GetParameters()
            .Select(parameter => DecodeParameter<TSpec>(parameter.Name!, table, context))
            .ToArray();

        return (TSpec)constructor.Invoke(arguments);
    }

    private static object? DecodeParameter<TSpec>(
        string parameterName,
        LuaTable table,
        LuaConversionContext context)
    {
        var property = typeof(TSpec).GetProperty(
                parameterName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException(
                $"Could not find property '{parameterName}' on Lua spec '{typeof(TSpec)}'.");
        var attribute = property.GetCustomAttribute<LuaConverterAttribute>()
            ?? throw new InvalidOperationException(
                $"Property '{typeof(TSpec)}.{property.Name}' must declare a Lua converter.");
        var source = table[attribute.FieldName];
        var candidates = attribute.ConverterTypes
            .Select(converterType => ResolveConverter(converterType, property.PropertyType, source, context))
            .Where(candidate => candidate is not null)
            .ToArray();

        return candidates.Length switch
        {
            1 => candidates[0]!(),
            0 => throw new InvalidOperationException(
                $"No converter on '{typeof(TSpec)}.{property.Name}' accepts Lua value type '{source.Type}'."),
            _ => throw new InvalidOperationException(
                $"Multiple converters on '{typeof(TSpec)}.{property.Name}' accept Lua value type '{source.Type}'."),
        };
    }

    private static Func<object?>? ResolveConverter(
        Type converterType,
        Type targetType,
        LuaValue source,
        LuaConversionContext context)
    {
        var converterInterface = converterType.GetInterfaces()
            .SingleOrDefault(candidate => candidate.IsGenericType
                                          && candidate.GetGenericTypeDefinition() == typeof(IConverter<,>)
                                          && candidate.GetGenericArguments()[1] == targetType);
        if (converterInterface is null)
        {
            return null;
        }

        var sourceType = converterInterface.GetGenericArguments()[0];
        object sourceValue;
        try
        {
            sourceValue = ReadSource(source, sourceType);
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        var converter = context.Services.GetRequiredService(converterType);
        var method = converterInterface.GetMethod("ConvertToTarget")!;
        return () => method.Invoke(converter, [sourceValue, context]);
    }

    private static object ReadSource(LuaValue value, Type sourceType)
    {
        if (sourceType == typeof(LuaValue))
        {
            return value;
        }

        if (sourceType == typeof(double) && value.Type == LuaValueType.Number)
        {
            return value.Read<double>();
        }

        if (sourceType == typeof(int) && value.Type == LuaValueType.Number)
        {
            return (int)value.Read<double>();
        }

        if (sourceType == typeof(LuaFunction) && value.Type == LuaValueType.Function)
        {
            return value.Read<LuaFunction>();
        }

        throw new InvalidOperationException($"Lua value type '{value.Type}' does not convert to '{sourceType}'.");
    }
}
