namespace DCLib.Effects.LuaHost.Character;

using Builder;
using Converters;
using Core.Data.Types;
using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.CharacterService;
using NuLua;

internal static class LuaCharacter
{
    public static LuaStateBuilder<TState> RegisterCharacterTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Character")
            .CreateFunction<IsColourFunction, IsColourFunction.Request>("IsColour")
            .CreateFunction<IsLevelFunction, IsLevelFunction.Request>("IsLevel");
        return builder;
    }

    public sealed class IsColourFunction : ILuaFunction<IsColourFunction.Request>
    {
        private readonly ILuaConverter<GameCharacterId> characterIdConverter;
        private readonly ILuaConverter<int> intConverter;
        private readonly ICharacterService characterService;

        public record Request(GameCharacterId CharacterId, Colour Colour);

        public IsColourFunction(
            ILuaConverter<GameCharacterId> characterIdConverter,
            ILuaConverter<int> intConverter,
            ICharacterService characterService)
        {
            this.characterIdConverter = characterIdConverter;
            this.intConverter = intConverter;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args)
        {
            return new Request(
                characterIdConverter.ConvertToEngine(args[0]),
                (Colour)intConverter.ConvertToEngine(args[1]));
        }

        public LuaValue Handle(Request request) =>
            (characterService.GetColour(request.CharacterId) & request.Colour) == request.Colour;
    }

    public sealed class IsLevelFunction : ILuaFunction<IsLevelFunction.Request>
    {
        private readonly ILuaConverter<GameCharacterId> characterIdConverter;
        private readonly ILuaConverter<int> intConverter;
        private readonly ICharacterService characterService;

        public record Request(GameCharacterId CharacterId, int Level);

        public IsLevelFunction(
            ILuaConverter<GameCharacterId> characterIdConverter,
            ILuaConverter<int> intConverter,
            ICharacterService characterService)
        {
            this.characterIdConverter = characterIdConverter;
            this.intConverter = intConverter;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args)
        {
            return new Request(
                characterIdConverter.ConvertToEngine(args[0]),
                intConverter.ConvertToEngine(args[1]));
        }

        public LuaValue Handle(Request request) =>
            characterService.GetLevel(request.CharacterId) == request.Level;
    }
}
