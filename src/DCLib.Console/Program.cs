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

const int GabumonName = 0;
const string GabumonSetId = "BT1-029";

Dictionary<int, string> CardNames = new()
{
    {GabumonName, "Gabumon"}
};

Dictionary<StringIdentifier, string?> StringValues = new()
{
    { new(GabumonSetId, 0), "Draw 1 card." }
};

var card = new Card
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
    .AddSingleton<GameHandler>()
    .TryAddScoped<IGameMessageService>(sp => new GameMessageService(CardNames, StringValues, sp.GetRequiredService<IAbilityService>(), sp.GetRequiredService<ICardService>()));
var serviceProvider = serviceBuilder.BuildServiceProvider();
var gameHandler = serviceProvider.GetRequiredService<GameHandler>();

while (true)
{
    await gameHandler.HandleAsync(CancellationToken.None);
}