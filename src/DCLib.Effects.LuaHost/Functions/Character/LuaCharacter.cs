namespace DCLib.Effects.LuaHost.Functions.Character;

using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using NuLua;

internal static class LuaCharacter
{
    public static LuaStateBuilder<TState> RegisterCharacterTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Character")
            .CreateFunction<GetController, GetController.Request>("GetController")
            .CreateFunction<IsColourFunction, IsColourFunction.Request>("IsColour")
            .CreateFunction<IsLevelFunction, IsLevelFunction.Request>("IsLevel")
            .CreateFunction<IsNameFunction, IsNameFunction.Request>("IsName")
            .CreateFunction<GetTopCardFunction, GetTopCardFunction.Request>("GetTopCard")
            .CreateFunction<GetDigivolutionCardsFunction, GetDigivolutionCardsFunction.Request>("GetDigivolutionCards")
            .CreateFunction<GetDpFunction, GetDpFunction.Request>("GetDP")
            .CreateFunction<DigivolveFunction, DigivolveFunction.Request>("Digivolve")
            .CreateAsyncFunction<MergeFunction, MergeFunction.Request>("Merge");
        return builder;
    }

    public sealed class GetController : ILuaFunction<GetController.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId);

        public GetController(
            ILuaFuncArgumentsReader argumentsReader,
            ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args)
        {
            return argumentsReader.Read<Request>(args);
        }

        public LuaValue Handle(Request request)
        {
            var result = characterService.GetController(request.CharacterId);
            return LuaValue.FromNumber((int)result);
        }
    }


    public sealed class GetDigivolutionCardsFunction : ILuaFunction<GetDigivolutionCardsFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;
        private readonly ILuaConverter<IReadOnlyList<GameCardId>> groupConverter;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId);

        public GetDigivolutionCardsFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ICharacterService characterService,
            ILuaConverter<IReadOnlyList<GameCardId>> groupConverter)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
            this.groupConverter = groupConverter;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            groupConverter.ConvertToScript(characterService.GetDigivolutionCards(request.CharacterId));
    }

    public sealed class GetTopCardFunction : ILuaFunction<GetTopCardFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;
        private readonly ILuaConverter<GameCardId> cardConverter;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId);

        public GetTopCardFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ICharacterService characterService,
            ILuaConverter<GameCardId> cardConverter)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
            this.cardConverter = cardConverter;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            cardConverter.ConvertToScript(characterService.GetTopCard(request.CharacterId));
    }

    public sealed class IsColourFunction : ILuaFunction<IsColourFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId,
            [LuaFuncArgument(1, typeof(ILuaConverter<int>))] Colour Colour);

        public IsColourFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            (characterService.GetColour(request.CharacterId) & request.Colour) == request.Colour;
    }

    public sealed class IsLevelFunction : ILuaFunction<IsLevelFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId,
            [LuaFuncArgument(1)] int Level);

        public IsLevelFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            characterService.GetLevel(request.CharacterId) == request.Level;
    }

    public sealed class IsNameFunction : ILuaFunction<IsNameFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId,
            [LuaFuncArgument(1)] int CardName);

        public IsNameFunction(
            ILuaFuncArgumentsReader argumentsReader,
            ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            characterService.GetNames(request.CharacterId).Contains(request.CardName);
    }
    
    public sealed class GetDpFunction : ILuaFunction<GetDpFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId);

        public GetDpFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            LuaValue.FromNumber(characterService.GetDp(request.CharacterId));
    }

    /// <summary>
    /// <c>character:Digivolve(card)</c>: places the card on top of the character, which pushes the old top card down into its digivolution cards.
    /// Returns true if the card was added, false if the engine refused the move. It only moves the cards: the memory cost is paid by the Procedure
    /// that runs it, and the Digivolved trigger event is raised by the engine once that Procedure's operation succeeds.
    /// </summary>
    public sealed class DigivolveFunction : ILuaFunction<DigivolveFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId,
            [LuaFuncArgument(1)] GameCardId CardId);

        public DigivolveFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) =>
            characterService.AddAsTopCard(request.CharacterId, request.CardId);
    }

    /// <summary>
    /// <c>character:Merge(other)</c>: merges <c>other</c> into the character, as one step of DNA Digivolution. <c>other</c> leaves the field, which
    /// effects and interrupting abilities can stop, and its cards go under the character's own. Returns true if merged, false if it was refused.
    /// It only moves the cards: the cost, the draw and the Digivolved trigger event belong to the Procedure that runs it.
    /// </summary>
    public sealed class MergeFunction : IAsyncLuaFunction<MergeFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request(
            [LuaFuncArgument(0)] GameCharacterId CharacterId,
            [LuaFuncArgument(1)] GameCharacterId OtherId);

        public MergeFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
            await characterService.MergeCharacters(request.CharacterId, request.OtherId, cancellationToken);
    }
}
