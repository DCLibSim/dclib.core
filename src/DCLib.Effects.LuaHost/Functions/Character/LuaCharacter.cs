namespace DCLib.Effects.LuaHost.Functions.Character;

using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Builder;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters.LuaUserData;
using DCLib.Effects.LuaHost.Exceptions;
using DCLib.Effects.LuaHost.Functions.Flags;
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
            .CreateFunction<AddToDigivolutionCardFunction, AddToDigivolutionCardFunction.Request>("AddToDigivolutionCard")
            .CreateFunction<GetDigivolutionCardsFunction, GetDigivolutionCardsFunction.Request>("GetDigivolutionCards")
            .CreateFunction<GetDpFunction, GetDpFunction.Request>("GetDP")
            .CreateFunction<IsSuspendedFunction, IsSuspendedFunction.Request>("IsSuspended")
            .CreateFunction<IsTamerFunction, IsTamerFunction.Request>("IsTamer")
            .CreateFunction<DigivolveFunction, DigivolveFunction.Request>("Digivolve")
            .CreateAsyncFunction<MergeFunction, MergeFunction.Request>("Merge")
            .CreateFunction<RegisterFlagFunction, RegisterFlagRequest>("RegisterFlag")
            .CreateFunction<GetFlagFunction, GetFlagRequest>("GetFlag");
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
    
    /// <summary><c>character:IsSuspended()</c>: whether the character is suspended.</summary>
    public sealed class IsSuspendedFunction : ILuaFunction<IsSuspendedFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

        public IsSuspendedFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => characterService.IsSuspended(request.CharacterId);
    }

    /// <summary><c>character:IsTamer()</c>: whether the character is a Tamer, as <see cref="ICharacterService.IsTamer"/> says.</summary>
    public sealed class IsTamerFunction : ILuaFunction<IsTamerFunction.Request>
    {
        private readonly ILuaFuncArgumentsReader argumentsReader;
        private readonly ICharacterService characterService;

        public record Request([LuaFuncArgument(0)] GameCharacterId CharacterId);

        public IsTamerFunction(ILuaFuncArgumentsReader argumentsReader, ICharacterService characterService)
        {
            this.argumentsReader = argumentsReader;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args) => argumentsReader.Read<Request>(args);

        public LuaValue Handle(Request request) => characterService.IsTamer(request.CharacterId);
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
    /// <c>character:Merge(material)</c>: adds a DNA Digivolution material under the character's own cards. The material is either a character
    /// or a card, and the engine tells which from the kind of id, so a script runs the same call for both:
    /// a character leaves the field (which effects and interrupting abilities can stop) and its whole stack goes under the character's cards,
    /// and a card (for example, one from the hand) goes under the character's cards on its own.
    /// Returns true if it was merged, false if it was refused. It only moves the cards: the cost, the draw and the Digivolved trigger event
    /// belong to the Procedure or effect that runs it.
    /// </summary>
    public sealed class MergeFunction : IAsyncLuaFunction<MergeFunction.Request>
    {
        private readonly ILuaConverter<GameCharacterId> characterConverter;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ICharacterService characterService;

        /// <param name="CharacterId">The character that receives the material.</param>
        /// <param name="MaterialCharacter">The material, when it is a character.</param>
        /// <param name="MaterialCard">The material, when it is a card.</param>
        public record Request(GameCharacterId CharacterId, GameCharacterId? MaterialCharacter, GameCardId? MaterialCard);

        public MergeFunction(
            ILuaConverter<GameCharacterId> characterConverter,
            ILuaConverter<GameCardId> cardConverter,
            ICharacterService characterService)
        {
            this.characterConverter = characterConverter;
            this.cardConverter = cardConverter;
            this.characterService = characterService;
        }

        public Request Decode(LuaFuncArguments args)
        {
            var characterId = characterConverter.ConvertToEngine(args[0]);
            var material = args[1];
            if (material.Type is not LuaValueType.UserData)
            {
                throw new InvalidLuaDataTypeException<GameCharacterId>(material);
            }

            return material.Read<LuaId>().Kind switch
            {
                LuaIdKind.Card => new Request(characterId, null, cardConverter.ConvertToEngine(material)),
                LuaIdKind.Character => new Request(characterId, characterConverter.ConvertToEngine(material), null),
                _ => throw new InvalidLuaDataTypeException<GameCharacterId>(material),
            };
        }

        public async ValueTask<LuaValue> HandleAsync(Request request, CancellationToken cancellationToken) =>
            request.MaterialCharacter is { } character
                ? await characterService.MergeCharacters(request.CharacterId, character, cancellationToken)
                : characterService.AddToDigivolutionCard(request.CharacterId, request.MaterialCard!.Value);
    }

    /// <summary>
    /// <c>character:AddToDigivolutionCard(card [, index])</c>: places the card among the character's digivolution cards, as
    /// <see cref="ICharacterService.AddToDigivolutionCard"/> does. <c>index</c> is <c>DIGIVOLUTION_INDEX_UNDER_TOP_CARD</c> for directly under the top card,
    /// another position counted from there, or <c>DIGIVOLUTION_INDEX_BOTTOM</c> (the default) for the bottom. It is only the move: no cost is paid and no
    /// event is raised. Returns true if the card was added, and false if the move was not allowed (for example, either card is a token).
    /// </summary>
    public sealed class AddToDigivolutionCardFunction : ILuaFunction<AddToDigivolutionCardFunction.Request>
    {
        private readonly ILuaConverter<GameCharacterId> characterConverter;
        private readonly ILuaConverter<GameCardId> cardConverter;
        private readonly ILuaConverter<int> intConverter;
        private readonly ICharacterService characterService;

        public sealed record Request(GameCharacterId CharacterId, GameCardId CardId, int Index);

        public AddToDigivolutionCardFunction(
            ILuaConverter<GameCharacterId> characterConverter,
            ILuaConverter<GameCardId> cardConverter,
            ILuaConverter<int> intConverter,
            ICharacterService characterService)
        {
            this.characterConverter = characterConverter;
            this.cardConverter = cardConverter;
            this.intConverter = intConverter;
            this.characterService = characterService;
        }

        // The index is optional, so the arguments are read by hand.
        public Request Decode(LuaFuncArguments args) => new(
            characterConverter.ConvertToEngine(args[0]),
            cardConverter.ConvertToEngine(args[1]),
            args.Length > 2 && args[2].Type is not LuaValueType.Nil ? intConverter.ConvertToEngine(args[2]) : DigivolutionCardIndex.Bottom);

        public LuaValue Handle(Request request) => characterService.AddToDigivolutionCard(request.CharacterId, request.CardId, request.Index);
    }

    /// <summary>
    /// <c>character:RegisterFlag(group [, reset])</c>: registers a flag on the character, the state an Event Hook records for other abilities to read.
    /// <c>group</c> is the script's own flag id (a whole number, not negative). The optional <c>reset</c> is the event that clears the flag
    /// (for example <c>RESET_END_OF_TURN</c>); without it the flag is never reset. Registering the same flag again adds one to its count.
    /// A character and its card are different handlers: read the flag with <c>character:GetFlag(group)</c>.
    /// </summary>
    public sealed class RegisterFlagFunction : RegisterFlagFunctionBase
    {
        private readonly ILuaConverter<GameCharacterId> characterConverter;

        public RegisterFlagFunction(
            ILuaConverter<GameCharacterId> characterConverter,
            ILuaConverter<int> intConverter,
            IAbilityService abilityService)
            : base(intConverter, abilityService)
        {
            this.characterConverter = characterConverter;
        }

        protected override AbilityHandler ReadHandler(LuaValue source) => characterConverter.ConvertToEngine(source);
    }

    /// <summary>
    /// <c>character:GetFlag(group)</c>: how many times the flag has been registered on the character without being reset. 0 means it is not set.
    /// 0 is truthy in Lua, so test it with <c>character:GetFlag(group) &gt; 0</c>.
    /// </summary>
    public sealed class GetFlagFunction : GetFlagFunctionBase
    {
        private readonly ILuaConverter<GameCharacterId> characterConverter;

        public GetFlagFunction(
            ILuaConverter<GameCharacterId> characterConverter,
            ILuaConverter<int> intConverter,
            IAbilityService abilityService)
            : base(intConverter, abilityService)
        {
            this.characterConverter = characterConverter;
        }

        protected override AbilityHandler ReadHandler(LuaValue source) => characterConverter.ConvertToEngine(source);
    }
}
