namespace DCLib.Console.Services;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.CardService;
using Core.Rules.Abstractions.Services.GameMessageService;
using Core.Rules.Abstractions.Services.GameMessageService.Types;
using Core.Rules.Abstractions.Types;
using Console = System.Console;

internal sealed class GameMessageService : IGameMessageService
{
    private readonly Dictionary<int, string> cardNames;
    private readonly Dictionary<StringIdentifier, string?> stringValues;
    private readonly IAbilityService abilityService;
    private readonly ICardService cardService;

    public GameMessageService(Dictionary<int, string> cardNames, Dictionary<StringIdentifier, string?> stringValues, IAbilityService abilityService, ICardService cardService)
    {
        this.cardNames = cardNames;
        this.stringValues = stringValues;
        this.abilityService = abilityService;
        this.cardService = cardService;
    }

    public Task<AbilityId> ChooseAbility(Player player, IEnumerable<AbilityId> abilities, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Choose one of the following abilities.");
        var index = 0;
        foreach (var ability in abilities)
        {
            var cardId = abilityService.GetSourceCard(ability) ?? abilityService.GetOriginalSourceCard(ability);
            var nameId = cardId is not null ? cardService.GetCardName(cardId.Value) : null;
            var cardName = nameId is not null ? cardNames.GetValueOrDefault(nameId.Value, "???") : "???";
            var description = stringValues.GetValueOrDefault(abilityService.GetAbilityDescription(ability)!, null);
            Console.WriteLine($"{index}: {cardName} {description ?? "???"}");
        }

        index = -1;
        do
        {
            var input = Console.ReadLine();
            if (!int.TryParse(input, out var chosenIndex) || chosenIndex < 0 || chosenIndex >= abilities.Count())
            {
                continue;
            }

            index = chosenIndex;
        } while (index is -1);

        return Task.FromResult(abilities.ElementAt(index));
    }

    public Task<IGameStateAction> ChooseOpenGameStateAction(Player player, IEnumerable<IGameStateAction> gameStateActions, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Choose an action to take.");
        var index = 0;
        foreach (var gameAction in gameStateActions)
        {
            var (actionString, cardNameId, cardSetId) = gameAction.ActionType switch
            {
                GameStateActionType.Play => ("Play", cardService.GetCardName(gameAction.Identifier), cardService.GetCardSetId(gameAction.Identifier)),
                GameStateActionType.Use => ("Use", cardService.GetCardName(gameAction.Identifier), cardService.GetCardSetId(gameAction.Identifier)),
                GameStateActionType.Digivolve => ("Digivolve", cardService.GetCardName(gameAction.Identifier), cardService.GetCardSetId(gameAction.Identifier)),
                GameStateActionType.Activate => ("Activate", cardService.GetCardName(abilityService.GetHandlerCard(gameAction.Identifier)!.Value), cardService.GetCardSetId(gameAction.Identifier)),
                GameStateActionType.Attack => ("Attack", null, null),
                _ => throw new InvalidOperationException($"Game State Action: {gameAction.ActionType} is not implemented."),
            };

            var cardName = cardNameId.HasValue ? cardNames.GetValueOrDefault(cardNameId.Value, "???") : "";
            Console.WriteLine($"{index}: {actionString} {cardName} | {cardSetId}");
            index++;
        }

        index = -1;
        do
        {
            var input = Console.ReadLine();
            if (!int.TryParse(input, out var chosenIndex) || chosenIndex < 0 || chosenIndex >= gameStateActions.Count())
            {
                continue;
            }

            index = chosenIndex;
        } while (index is -1);

        return Task.FromResult(gameStateActions.ElementAt(index));
    }
}