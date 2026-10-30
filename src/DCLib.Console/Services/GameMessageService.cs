namespace DCLib.Console.Services;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.GameMessageService;
using Core.Rules.Abstractions.Services.GameMessageService.Types;
using Core.Rules.Abstractions.Types;
using Console = System.Console;

internal sealed class GameMessageService : IGameMessageService
{
    private readonly Dictionary<int, string> cardNames;
    private readonly Dictionary<StringIdentifier, string?> stringValues;

    public GameMessageService(Dictionary<int, string> cardNames, Dictionary<StringIdentifier, string?> stringValues)
    {
        this.cardNames = cardNames;
        this.stringValues = stringValues;
    }

    public Task<AbilityId?> ChooseAbility(Player player, IEnumerable<AbilityId> abilities, bool cancellable = false, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Choose one of the following abilities.");
        var index = 0;
        foreach (var ability in abilities)
        {
            Console.WriteLine($"{index}: Ability {ability}");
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

        return Task.FromResult<AbilityId?>(abilities.ElementAt(index));
    }

    public Task<IGameStateAction> ChooseOpenGameStateAction(Player player, IEnumerable<IGameStateAction> gameStateActions, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Choose an action to take.");
        var index = 0;
        foreach (var gameAction in gameStateActions)
        {
            var actionString = gameAction.ActionType switch
            {
                GameStateActionType.Play => "Play",
                GameStateActionType.Use => "Use",
                GameStateActionType.Procedure => "Digivolve",
                GameStateActionType.Activate => "Activate",
                GameStateActionType.Attack => "Attack",
                _ => throw new NotSupportedException($"Game State Action: {gameAction.ActionType} is not implemented."),
            };

            Console.WriteLine($"{index}: {actionString} {gameAction.Identifier}");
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

    public Task<GameCardId?> ChooseCard(Player player, IEnumerable<GameCardId> cards, bool cancellable = false, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<GameCharacterId?> ChooseCharacter(Player player, IEnumerable<GameCharacterId> characters, bool cancellable = false, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    public Task<bool> ChooseYesNo(Player player, int activateAbilityString)
    {
        throw new NotImplementedException();
    }
}