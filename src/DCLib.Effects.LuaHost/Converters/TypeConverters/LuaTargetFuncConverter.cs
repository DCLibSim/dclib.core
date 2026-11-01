namespace DCLib.Effects.LuaHost.Converters.TypeConverters;

using DCLib.Core.Rules.Abstractions.Delegates;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Exceptions;
using NuLua;

internal sealed class LuaTargetFuncConverter(
    ILuaConverter<AbilityId> abilityIdConverter,
    ILuaConverter<GameCardId> cardIdConverter,
    ILuaConverter<GameCharacterId> characterIdConverter,
    ILuaConverter<int> intConverter) : ILuaConverter<TargetFunc>
{
    public TargetFunc ConvertToEngine(LuaValue source)
    {
        if (source.Type is not LuaValueType.Function)
        {
            throw new InvalidLuaDataTypeException<TargetFunc>(source);
        }

        var function = source.Read<LuaFunction>();
        return (self, card, character, player, ability) =>
        {
            var results = function.Invoke(
                abilityIdConverter.ConvertToScript(self),
                Optional(card, cardIdConverter),
                Optional(character, characterIdConverter),
                player is { } playerValue ? intConverter.ConvertToScript((int)playerValue) : LuaValue.Nil,
                Optional(ability, abilityIdConverter));
            return results[0].Read<bool>();
        };
    }

    public LuaValue ConvertToScript(TargetFunc target) =>
        throw new NotImplementedException("Converting engine target delegates to Lua is not needed for ability registration.");

    private static LuaValue Optional<T>(T? value, ILuaConverter<T> converter) where T : struct =>
        value is { } present ? converter.ConvertToScript(present) : LuaValue.Nil;
}
