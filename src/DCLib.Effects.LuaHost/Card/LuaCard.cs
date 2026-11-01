namespace DCLib.Effects.LuaHost.Card;

using Builder;
using NuLua;

internal static class LuaCard
{
    internal static LuaTableBuilder MapCardFunctions(
        this LuaTableBuilder builder,
        LuaTable definitions) =>
        builder.CreateFunction<Define, Define.Spec>("Define", definitions);

    internal sealed class Define(LuaTable definitions) : ILuaFunction<Define.Spec>
    {
        public Spec Decode(LuaFuncArguments args) =>
            new(args[0].Read<string>(), args[1].Read<LuaFunction>());

        public LuaValue Handle(Spec spec)
        {
            definitions[spec.CardNumber] = spec.Definition;
            return LuaValue.Nil;
        }

        internal sealed record Spec(string CardNumber, LuaFunction Definition);
    }
}
