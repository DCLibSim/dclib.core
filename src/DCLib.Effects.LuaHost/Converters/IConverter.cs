namespace DCLib.Effects.LuaHost.Converters;

using NuLua;
using NuLua.Lua54;

internal interface IConverter<TSource, TTarget>
{
    public TTarget ConvertToTarget(TSource source, LuaConversionContext context);

    public TSource ConvertToSource(TTarget target, LuaConversionContext context);
}

internal sealed record LuaConversionContext(
    Lua54State State,
    IServiceProvider Services,
    LuaFunctionInvoker Invoker,
    LuaTable FunctionReferences);
