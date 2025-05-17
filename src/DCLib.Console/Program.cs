// See https://aka.ms/new-console-template for more information
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using DCLib.Core.Scripts;
using DCLib.Core.Services.GameMessageService;
using NLua;

Console.WriteLine("Hello, World!");

var archetype = new Archetype(100);
Console.WriteLine((archetype == new Archetype(50)).ToString());

var lua = new Lua();
lua.RegisterDCLibFunctions();
lua.RegisterFunction("WriteMessage", typeof(Console).GetMethod("WriteLine", new[] { typeof(string) }));

var card = new Card
{
    Archetypes = [],
    Colour = Colour.Blue,
    Cost = 3,
    SetId = string.Empty,
    CardType = CardTypes.Digimon,
    CardName = 0
};

var gameService = new ConsoleGameMessageService();
var game = new Game(gameService, [card], []);

lua.DoFile(@"/mnt/Data/Ere/source/repos/DCLib/src/DCLib.Console/Gabumon.lua");

internal sealed class ConsoleGameMessageService : IGameMessageService
{
    public AbilityId ChooseAbility(Player player, List<AbilityId> chooseableAbilities)
    {
        throw new NotImplementedException();
    }

    public GameCardId ChooseCard(Player player, List<GameCardId> chooseableCards)
    {
        throw new NotImplementedException();
    }

    public GameInstanceId ChooseInstanceId(Player player, List<GameInstanceId> chooseableInstances)
    {
        throw new NotImplementedException();
    }

    public bool ChooseYesNo(Player player)
    {
        throw new NotImplementedException();
    }

    public void InitialiseGame(Dictionary<GameCardId, MessageCardData> cards)
    {
        throw new NotImplementedException();
    }

    public void UpdateGameCard(Guid fieldIdentifier, MessageCardData card)
    {
        throw new NotImplementedException();
    }
}