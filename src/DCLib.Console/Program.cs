// See https://aka.ms/new-console-template for more information
using DCLib.Core;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService;
using DCLib.Core.Repositories.ServiceCollectionExtensions;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.CardService;
using DCLib.Core.Services.ServiceCollectionExtensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

const int GabumonName = 1;
const string GabumonSetId = "BT1-029";

Dictionary<int, string> CardNames = new()
{
    {GabumonName, "Gabumon"}
};

Dictionary<StringIdentifier, string?> StringValues = new()
{
    { new(GabumonSetId, 0), "Draw 1 card." }
};

var gabumonCard = new Card
{
    Archetypes = [],
    Colour = Colour.Red,
    Cost = 0,
    SetId = GabumonSetId,
    CardType = CardTypes.Digimon,
    CardName = GabumonName
};

var dummyCard = new Card
{
    Archetypes = [],
    Colour = Colour.Red,
    Cost = 0,
    SetId = string.Empty,
    CardType = CardTypes.Digimon,
    CardName = 0
};

var serviceBuilder = new ServiceCollection();
serviceBuilder.RegisterGameRepositories()
    .RegisterGameServices()
    .AddSingleton<PuzzleHandler>()
    .TryAddScoped<IGameMessageService>(sp => new GameMessageService(CardNames, StringValues, sp.GetRequiredService<IAbilityService>(), sp.GetRequiredService<ICardService>()));
var serviceProvider = serviceBuilder.BuildServiceProvider();
var gameHandler = serviceProvider.GetRequiredService<PuzzleHandler>();

// Set up the Duel Puzzle
// Add Gabumon to Player 0's hand (the player)
gameHandler.AddCardToLocation((Player)0, gabumonCard, Location.Hand);

// Add some dummy cards to Player 0's deck for drawing
for (int i = 0; i < 5; i++)
{
    gameHandler.AddCardToLocation((Player)0, dummyCard, Location.Deck);
}

// Set memory to 5
gameHandler.SetMemory(5);

// Initialize the duel puzzle, executing all pending actions
gameHandler.InitializeDuelPuzzle();

// The puzzle is set up: Player 0 has Gabumon in hand, which has an on-play ability to draw 1 card.
// When played, it should trigger the ability and draw a card from the deck.

while (true)
{
    await gameHandler.HandleAsync(CancellationToken.None);
}