namespace DCLib.Effects.LuaHost.Converters.ParameterConverters;

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using NuLua;
using TypeConverters;

internal sealed class LuaFuncArgumentsReader(IServiceProvider serviceProvider) : ILuaFuncArgumentsReader
{
    public TRequest Read<TRequest>(LuaFuncArguments arguments)
    {
        var constructors = typeof(TRequest).GetConstructors(BindingFlags.Instance | BindingFlags.Public);
        if (constructors.Length != 1)
        {
            throw new InvalidOperationException(
                $"Request type '{typeof(TRequest).FullName}' must have exactly one public constructor.");
        }

        var constructor = constructors[0];
        var parameters = constructor.GetParameters();
        var values = new object?[parameters.Length];
        var indexes = new HashSet<int>();

        for (var index = 0; index < parameters.Length; index++)
        {
            var parameter = parameters[index];
            var argument = parameter.GetCustomAttribute<LuaFuncArgumentAttribute>()
                ?? throw new InvalidOperationException(
                    $"Parameter '{parameter.Name}' on request type '{typeof(TRequest).FullName}' " +
                    $"must declare {nameof(LuaFuncArgumentAttribute)}.");
            if (argument.Index < 0 || !indexes.Add(argument.Index))
            {
                throw new InvalidOperationException(
                    $"Request type '{typeof(TRequest).FullName}' has an invalid or duplicate Lua argument index {argument.Index}.");
            }

            var parameterType = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
            var defaultConverterType = parameterType.IsEnum ? typeof(int) : parameterType;
            var converterServiceType = argument.ConverterType
                ?? typeof(ILuaConverter<>).MakeGenericType(defaultConverterType);
            var converter = serviceProvider.GetRequiredService(converterServiceType);
            var converterContract = GetConverterContract(converterServiceType);
            var convertMethod = converterContract.GetMethod(nameof(ILuaConverter<>.ConvertToEngine))
                ?? throw new InvalidOperationException(
                    $"Converter service '{converterServiceType.FullName}' has no conversion method.");
            object? value;
            try
            {
                value = convertMethod.Invoke(converter, [arguments[argument.Index]]);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }

            if (parameterType.IsEnum && value is not null && !parameterType.IsInstanceOfType(value))
            {
                value = Enum.ToObject(parameterType, value);
            }
            else if (value is not null && !parameterType.IsInstanceOfType(value))
            {
                throw new InvalidOperationException(
                    $"Converter '{converterServiceType.FullName}' returned '{value.GetType().FullName}' " +
                    $"for request parameter '{parameter.Name}' of type '{parameterType.FullName}'.");
            }

            values[index] = value;
        }

        return (TRequest)constructor.Invoke(values);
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
