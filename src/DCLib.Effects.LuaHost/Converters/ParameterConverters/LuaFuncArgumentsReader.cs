namespace DCLib.Effects.LuaHost.Converters.ParameterConverters;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Exceptions;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using TypeConverters;

internal sealed class LuaFuncArgumentsReader(IServiceProvider serviceProvider) : ILuaFuncArgumentsReader
{
    public TRequest Read<TRequest>(LuaFuncArguments arguments)
    {
        var constructor = GetRequestConstructor<TRequest>();
        var parameters = constructor.GetParameters();
        var values = new object?[parameters.Length];
        var indexes = new HashSet<int>();

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var argument = parameter.GetCustomAttribute<LuaFuncArgumentAttribute>()
                ?? throw new InvalidLuaDataTypeException<TRequest>(
                    $"Parameter '{parameter.Name}' on request type '{typeof(TRequest).FullName}' " +
                    $"must declare {nameof(LuaFuncArgumentAttribute)}.");
            if (argument.Index < 0 || !indexes.Add(argument.Index))
            {
                throw new InvalidLuaDataTypeException<TRequest>(
                    $"Request type '{typeof(TRequest).FullName}' has an invalid or duplicate Lua argument index {argument.Index}.");
            }

            LuaValue argumentValue;
            if (arguments.Length > argument.Index && arguments[argument.Index].Type is not LuaValueType.Nil)
            {
                argumentValue = arguments[argument.Index];
            }
            else if (argument.Required)
            {
                // The argument is required, but there is no argument at that index.
                // This is a Lua Error, so we throw an exception.
                throw new MissingLuaFieldException(parameter.Name ?? typeof(TRequest).Name);
            }
            else
            {
                // As it is optional, and there is no argument, we pass null to the constructor. The converter will not be called.
                values[index] = null;
                continue;
            }

            values[index] = ConvertValue(
                parameter.ParameterType,
                argument.ConverterType,
                argumentValue,
                $"request parameter '{parameter.Name}'");
        }

        return (TRequest)constructor.Invoke(values);
    }

    public TRequest ReadTable<TRequest>(LuaTable table)
    {
        ArgumentNullException.ThrowIfNull(table);
        var constructor = GetRequestConstructor<TRequest>();
        var parameters = constructor.GetParameters();
        var values = new object?[parameters.Length];
        var keys = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var field = parameter.GetCustomAttribute<LuaTableFieldAttribute>()
                ?? throw new InvalidLuaDataTypeException<TRequest>(
                    $"Parameter '{parameter.Name}' on request type '{typeof(TRequest).FullName}' " +
                    $"must declare {nameof(LuaTableFieldAttribute)}.");
            if (string.IsNullOrWhiteSpace(field.Key) || !keys.Add(field.Key))
            {
                throw new InvalidLuaDataTypeException<TRequest>(
                    $"Request type '{typeof(TRequest).FullName}' has an invalid or duplicate Lua table field '{field.Key}'.");
            }

            var source = table[field.Key];
            var nullableType = Nullable.GetUnderlyingType(parameter.ParameterType);
            if (source.Type is LuaValueType.Nil && !field.Required)
            {
                values[index] = nullableType is not null
                    ? null
                    : parameter.ParameterType.IsValueType
                        ? Activator.CreateInstance(parameter.ParameterType)
                        : null;
                continue;
            }

            values[index] = ConvertValue(
                parameter.ParameterType,
                field.ConverterType,
                source,
                $"request parameter '{parameter.Name}' from table field '{field.Key}'");
        }

        return (TRequest)constructor.Invoke(values);
    }

    private static ConstructorInfo GetRequestConstructor<TRequest>()
    {
        var constructors = typeof(TRequest).GetConstructors(BindingFlags.Instance | BindingFlags.Public);
        if (constructors.Length != 1)
        {
            throw new InvalidOperationException(
                $"Request type '{typeof(TRequest).FullName}' must have exactly one public constructor.");
        }

        return constructors[0];
    }

    private object? ConvertValue(Type targetType, Type? converterType, LuaValue source, string context)
    {
        var effectiveType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        var defaultConverterType = effectiveType.IsEnum ? typeof(int) : effectiveType;
        var converterServiceType = ResolveConverterServiceType(converterType, defaultConverterType);
        var converter = serviceProvider.GetRequiredService(converterServiceType);
        var converterContract = GetConverterContract(converterServiceType);
        var convertMethod = converterContract.GetMethod(nameof(ILuaConverter<>.ConvertToEngine))
            ?? throw new InvalidOperationException(
                $"Converter service '{converterServiceType.FullName}' has no conversion method.");
        object? value;
        try
        {
            value = convertMethod.Invoke(converter, [source]);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }

        if (effectiveType.IsEnum && value is not null && !effectiveType.IsInstanceOfType(value))
        {
            value = Enum.ToObject(effectiveType, value);
        }
        else if (value is int intValue && effectiveType == typeof(uint) && intValue >= 0)
        {
            // Numbers arrive from Lua through the int converter; unsigned parameters are checked and widened here.
            value = (uint)intValue;
        }
        else if (value is not null && !effectiveType.IsInstanceOfType(value))
        {
            throw new InvalidOperationException(
                $"Converter '{converterServiceType.FullName}' returned '{value.GetType().FullName}' " +
                $"for {context} of type '{effectiveType.FullName}'.");
        }

        return value;
    }

    /// <summary>
    /// A converter hint is either a full converter service type (an <see cref="ILuaConverter{TEngine}"/> or a class implementing it),
    /// or the plain engine type, in which case it is the generic argument: <c>typeof(int)</c> means <c>ILuaConverter&lt;int&gt;</c>.
    /// </summary>
    private static Type ResolveConverterServiceType(Type? hint, Type defaultEngineType)
    {
        if (hint is null)
        {
            return typeof(ILuaConverter<>).MakeGenericType(defaultEngineType);
        }

        var isConverterType = (hint.IsGenericType && hint.GetGenericTypeDefinition() == typeof(ILuaConverter<>))
            || hint.GetInterfaces().Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ILuaConverter<>));
        return isConverterType ? hint : typeof(ILuaConverter<>).MakeGenericType(hint);
    }

    private static Type GetConverterContract(Type converterServiceType)
    {
        if (converterServiceType.IsGenericType &&
            converterServiceType.GetGenericTypeDefinition() == typeof(ILuaConverter<>))
        {
            return converterServiceType;
        }

        return converterServiceType.GetInterfaces().SingleOrDefault(type =>
                   type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ILuaConverter<>))
               ?? throw new InvalidOperationException(
                   $"Converter type '{converterServiceType.FullName}' must implement {typeof(ILuaConverter<>).Name}.");
    }
}