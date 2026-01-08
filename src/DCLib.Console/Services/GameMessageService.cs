using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService;
using DCLib.Core.Interfaces.GameMessageService.Types;

internal sealed class GameMessageService : IGameMessageService
{
    private readonly Dictionary<int, string> cardNames;
    private readonly Dictionary<StringIdentifier, string> stringValues;

    public GameMessageService(Dictionary<int, string> cardNames, Dictionary<StringIdentifier, string> stringValues)
    {
        this.cardNames = cardNames;
        this.stringValues = stringValues;
    }

    public Task<AbilityId> ChooseAbility(Player player, IEnumerable<AbilityId> abilities, CancellationToken cancellationToken = default)
    {
        Console.WriteLine("Choose one of the following abilities.");
        var index = 0;
        foreach (var ability in abilities)
        {
            
            Console.WriteLine($"{index}: {}");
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

    public Task<IGameStateAction> ChooseOpenGameStateAction(Player player, IEnumerable<IGameStateAction> gameStateAction, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
