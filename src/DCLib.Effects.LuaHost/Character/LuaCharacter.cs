namespace DCLib.Effects.LuaHost.Character;

using Builder;
using Converters;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using NuLua;

internal static class LuaCharacter
{
    internal static LuaTableBuilder MapCharacterFunctions(
        this LuaTableBuilder builder,
        GameCharacterId characterId) =>
        builder
            .CreateFunction<IsColour, IsColour.Spec>("IsColour", characterId)
            .CreateFunction<IsLevel, IsLevel.Spec>("IsLevel", characterId);

    internal sealed class IsColour(
        ICharacterService characterService,
        LuaIntConverter intConverter,
        LuaValueWriter valueWriter,
        GameCharacterId characterId)
        : ILuaFunction<IsColour.Spec>
    {
        public Spec Decode(LuaFuncArguments args) =>
            new((Colour)(intConverter.Read(args[1])
                ?? throw new ArgumentException("IsColour requires a colour value.")));

        public LuaValue Handle(Spec spec) =>
            valueWriter.ToLuaValue((characterService.GetColour(characterId) & spec.Colour) != 0);

        internal sealed record Spec(Colour Colour);
    }

    internal sealed class IsLevel(
        ICharacterService characterService,
        LuaIntConverter intConverter,
        LuaValueWriter valueWriter,
        GameCharacterId characterId)
        : ILuaFunction<IsLevel.Spec>
    {
        public Spec Decode(LuaFuncArguments args) =>
            new(intConverter.Read(args[1])
                ?? throw new ArgumentException("IsLevel requires a level value."));

        public LuaValue Handle(Spec spec) =>
            valueWriter.ToLuaValue(characterService.GetLevel(characterId) == spec.Level);

        internal sealed record Spec(int Level);
    }
}
