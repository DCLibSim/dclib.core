namespace DCLib.Effects.LuaHost.Builder;

using NuLua;

/// <summary>
/// A Lua function that decodes its arguments and returns a Lua value.
/// </summary>
internal interface ILuaFunction<TRequest>
{
    public TRequest Decode(LuaFuncArguments args);

    public LuaValue Handle(TRequest request);
}
