// See https://aka.ms/new-console-template for more information

using DCLib.Console.Services;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.ServiceCollectionExtensions;
using DCLib.Core.Rules.Services.ServiceCollectionExtensions;
using DCLib.Effects.Lua;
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
gameHandler.AddCardToLocation((Player)0, gabumonCard, Location.Hand);
{
    gameHandler.AddCardToLocation((Player)0, dummyCard, Location.Deck);
}

// Set memory to 5
gameHandler.SetMemory(5);

// Initialize the duel puzzle, executing all pending actions
gameHandler.InitializeDuelPuzzle();

// Now that the puzzle is initialized, register the effects for the cards
// When played, it should trigger the ability and draw a card from the deck.
var abilityService = serviceProvider.GetRequiredService<IAbilityService>();
var cardService = serviceProvider.GetRequiredService<ICardService>();
var effectLoader = new LuaEffectLoader(cardService, abilityService);

// Note: In a full implementation, we would iterate through cards and register effects.
// For now, we're manually registering the Gabumon cards we added.
// The effects will be registered when cards are played during the game loop.

while (true)
{
    await gameHandler.HandleAsync(CancellationToken.None);
}