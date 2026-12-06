namespace DCLib.Effects.LuaHost.UnitTests.BDNA_001LuaScriptShould;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CharacterService;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using Helpers;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

/// <summary>
/// Blast DNA Digivolution (BDNA-001.lua) is a [Counter] effect used from the hand, and it is also this suite's test of Counter timing.
/// Player 0 attacks player 1's player, and player 1 is offered the Counter in the Counter step of that attack. Its two materials are
/// one of player 1's characters on the field and one card in player 1's hand, which meet the card's DNA requirement (Red Level 3, then
/// Blue Level 3) in either arrangement. A new character is created from the card and the materials go under it in requirement order.
/// The card script loads BlastDnaDigivolve.lua itself, and DnaDigivolve.lua and Digivolve.lua come in through it.
/// Not compiled or run when written. The draw has no public query, so it is not asserted here.
/// ASSUMED (not verified): that the Counter prompt is the cancellable <c>ChooseAbility</c> (as in AttackProcessShould) and the triggered-ability
/// prompt is not, that player 0's character can attack as soon as it is created on the field, that the engine offers the Counter
/// through <c>ChooseAbility</c> as in AttackProcessShould, and that a prompt for the one valid character or card may still be asked, so
/// those prompts are answered with the first option.
/// </summary>
public sealed class LuaBlastDnaDigivolveShould
{
    private const string BlastNumber = "BDNA-001";
    private const string WatcherNumber = "WATCH-002";
    private const int FieldBaseName = 1;
    private const int FieldTopName = 2;
    private const int HandMaterialName = 3;
    private const int BlastCardName = 4;

    private static readonly Player Attacking = new(0);
    private static readonly Player Defending = new(1);

    /// <summary>
    /// Scenario: player 1's field character is Red Level 3 (meets the first requirement) and the hand has a Blue Level 3 card (the second).
    /// Expected: one new character, topped by the Blast DNA card, with the field character's top card and digivolution cards first and then the hand card.
    /// </summary>
    [Fact]
    public async Task PutTheFieldCharactersCardsBeforeTheHandCardWhenTheCharacterMeetsTheFirstRequirement()
    {
        var arranged = await ArrangeAsync(fieldColour: Colour.Red, handColour: Colour.Blue);
        var characterService = arranged.Setup.ServiceProvider.GetRequiredService<ICharacterService>();
        var fieldCards = Stack(characterService, arranged.FieldId);

        var run = await RunAttackAsync(arranged);

        Assert.Equal(1, run.CounterOffers);
        var merged = Assert.Single(DefendersCharacters(arranged.Setup));
        Assert.NotEqual(arranged.FieldId, merged);
        Assert.Equal(arranged.BlastCardId, characterService.GetTopCard(merged));
        Assert.Equal([..fieldCards, arranged.HandMaterialId], characterService.GetDigivolutionCards(merged));
    }

    /// <summary>
    /// Scenario: player 1's field character is Blue Level 3 (meets the second requirement) and the hand has a Red Level 3 card (the first).
    /// Expected: one new character, topped by the Blast DNA card, with the hand card first and then the field character's top card and
    /// digivolution cards, because the order follows the requirements and not where the materials came from.
    /// </summary>
    [Fact]
    public async Task PutTheHandCardBeforeTheFieldCharactersCardsWhenTheHandCardMeetsTheFirstRequirement()
    {
        var arranged = await ArrangeAsync(fieldColour: Colour.Blue, handColour: Colour.Red);
        var characterService = arranged.Setup.ServiceProvider.GetRequiredService<ICharacterService>();
        var fieldCards = Stack(characterService, arranged.FieldId);

        var run = await RunAttackAsync(arranged);

        Assert.Equal(1, run.CounterOffers);
        var merged = Assert.Single(DefendersCharacters(arranged.Setup));
        Assert.Equal(arranged.BlastCardId, characterService.GetTopCard(merged));
        Assert.Equal([arranged.HandMaterialId, ..fieldCards], characterService.GetDigivolutionCards(merged));
    }

    /// <summary>
    /// Scenario: the hand card has the same colour as the field character (both Red), so there is no Blue card for the second requirement.
    /// Expected: the Counter is not offered during the attack, and the field character is untouched.
    /// </summary>
    [Fact]
    public async Task NotOfferTheCounterWithoutAMatchingHandCard()
    {
        var arranged = await ArrangeAsync(fieldColour: Colour.Red, handColour: Colour.Red);

        var run = await RunAttackAsync(arranged);

        Assert.Equal(0, run.CounterOffers);
        Assert.Equal([arranged.FieldId], DefendersCharacters(arranged.Setup));
    }

    /// <summary>
    /// Scenario: the same as the first test, with a watcher on player 1's field listening to Digivolved.
    /// Expected: a Blast DNA Digivolution is a Digivolution, so the watcher is offered exactly once. This effect raises the event itself,
    /// because only a Procedure's operation has the engine do it.
    /// </summary>
    [Fact]
    public async Task RaiseDigivolvedOnce()
    {
        var arranged = await ArrangeAsync(fieldColour: Colour.Red, handColour: Colour.Blue, withWatcher: true);

        var run = await RunAttackAsync(arranged);

        Assert.Equal(1, run.CounterOffers);
        Assert.Equal(1, run.WatcherOffers);
    }

    /// <summary>
    /// Scenario: the card also has its normal DNA Digivolution, registered from the same DNA requirement. Player 0 owns the card, with a Red
    /// Level 3 and a Blue Level 3 character on the field, and chooses the Procedure in the Main phase.
    /// Expected: the two characters merge into one new character topped by the card, so the Procedure and the Counter share one requirement.
    /// </summary>
    [Fact]
    public async Task OfferTheNormalDnaDigivolutionProcedureFromTheSameCard()
    {
        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        puzzleHandler.InitializeDuelPuzzle();

        GameCharacterId OnField(Colour colour, int name)
        {
            var cardId = puzzleHandler.AddCardToLocation(
                Attacking,
                new Card { SetId = "BT1-001", CardType = CardTypes.Digimon, CharacterColour = colour, Level = 3, CardName = name, PlayCost = 3, Dp = 3000 },
                Location.BattleArea | Location.TopCard);
            return puzzleHandler.CreateCharacterOnField(Attacking, cardId, Location.BattleArea);
        }

        var first = OnField(Colour.Red, FieldBaseName);
        var second = OnField(Colour.Blue, HandMaterialName);
        var blastCardId = puzzleHandler.AddCardToLocation(
            Attacking,
            new Card { SetId = BlastNumber, CardType = CardTypes.Digimon, CharacterColour = Colour.Red, Level = 4, CardName = BlastCardName, PlayCost = 6, Dp = 6000 },
            Location.Hand);
        await setup.LuaScriptRuntime.InitialiseAsync(
            await EmbeddedScripts.ReadAsync("Initialise.lua"),
            new Dictionary<string, string> { [BlastNumber] = await EmbeddedScripts.ReadAsync("BDNA-001.lua") });
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(blastCardId, BlastNumber);
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();
        var firstTop = characterService.GetTopCard(first);
        var secondTop = characterService.GetTopCard(second);

        var chosen = false;
        var passed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var procedure = chosen ? null : actions.OfType<ProcedureCardAction>().FirstOrDefault();
                if (procedure is not null)
                {
                    chosen = true;
                    return procedure;
                }

                passed = chosen;
                return actions.OfType<PassTurnAction>().First();
            });
        for (var i = 0; i < 80 && !passed; i++)
        {
            await puzzleHandler.HandleAsync();
        }

        Assert.True(chosen, "The card's DNA Digivolution Procedure should have been offered.");
        var merged = Assert.Single(setup.ServiceProvider.GetRequiredService<IGameStateService>()
            .GetMatchingCharacters(Attacking, _ => true, Location.BattleArea, 0, []));
        Assert.Equal(blastCardId, characterService.GetTopCard(merged));
        Assert.Equal([firstTop, secondTop], characterService.GetDigivolutionCards(merged));
    }

    /// <summary>
    /// Scenario: a card script registers Blast DNA Digivolution without the card's DNA Digivolution requirement.
    /// Expected: registration fails, because a Blast DNA Digivolution is built on a DNA Digivolution requirement.
    /// </summary>
    [Fact]
    public async Task RefuseToRegisterWithoutTheCardsDnaRequirement()
    {
        var setup = LuaPuzzleMockCreator.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        var cardId = setup.PuzzleHandler.AddCardToLocation(
            Defending,
            new Card { SetId = "BDNA-BAD", CardType = CardTypes.Digimon, CharacterColour = Colour.Red, Level = 4, CardName = 9, PlayCost = 6, Dp = 6000 },
            Location.Hand);
        const string script = """
            if not BlastDnaDigivolve then Game.LoadScript("BlastDnaDigivolve.lua") end
            local s, id = GetId()
            function s.initial_function(card)
                BlastDnaDigivolve.Register({ card = card })
            end
            """;

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), new Dictionary<string, string> { ["BDNA-BAD"] = script });

        await Assert.ThrowsAnyAsync<Exception>(() => setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(cardId, "BDNA-BAD"));
    }

    private record Run(int CounterOffers, int WatcherOffers);

    private record Arranged(
        LuaPuzzleMockCreator Setup,
        GameCharacterId AttackerId,
        GameCharacterId FieldId,
        GameCardId HandMaterialId,
        GameCardId BlastCardId);

    // The character's cards, top card first, then its digivolution cards.
    private static List<GameCardId> Stack(ICharacterService characterService, GameCharacterId characterId) =>
        [characterService.GetTopCard(characterId), ..characterService.GetDigivolutionCards(characterId)];

    private static IReadOnlyList<GameCharacterId> DefendersCharacters(LuaPuzzleMockCreator setup) =>
        setup.ServiceProvider.GetRequiredService<IGameStateService>()
            .GetMatchingCharacters(Defending, c => !IsWatcher(setup, c), Location.BattleArea, 0, []);

    // The watcher (when there is one) is the only Level 2 character, so it is told apart by its level.
    private static bool IsWatcher(LuaPuzzleMockCreator setup, GameCharacterId characterId) =>
        setup.ServiceProvider.GetRequiredService<ICharacterService>().GetLevel(characterId) == 2
        && setup.ServiceProvider.GetRequiredService<ICharacterService>().GetDigivolutionCards(characterId).Count == 0;

    private static string WatcherScript => """
        local s, id = GetId()
        function s.initial_function(card)
            Ability.Register({
                source = card, handler = card, desc = 7,
                type = ABILITY_TYPE_TRIGGERED,
                modifier = ABILITY_MODIFIER_OPTIONAL | ABILITY_MODIFIER_CHARACTER | ABILITY_MODIFIER_FIELD,
                location = LOCATION_BATTLE_AREA,
                trigger = TRIGGER_DIGIVOLVED,
                condition = function() return true end,
                operation = function() end
            })
        end
        """;

    private static async Task<Arranged> ArrangeAsync(Colour fieldColour, Colour handColour, bool withWatcher = false)
    {
        var blastScript = await EmbeddedScripts.ReadAsync("BDNA-001.lua");

        var setup = LuaPuzzleMockCreator.Create();
        var puzzleHandler = setup.PuzzleHandler;
        puzzleHandler.InitializeDuelPuzzle();
        var characterService = setup.ServiceProvider.GetRequiredService<ICharacterService>();

        // Player 0 attacks with a Digimon of their own.
        var attackerCard = puzzleHandler.AddCardToLocation(Attacking, Digimon(Colour.Yellow, 3, 20), Location.BattleArea | Location.TopCard);
        var attackerId = puzzleHandler.CreateCharacterOnField(Attacking, attackerCard, Location.BattleArea);

        // Player 1's field character: a Level 2 base card with a Level 3 card digivolved onto it, so it has a top card and a digivolution card.
        var baseCardId = puzzleHandler.AddCardToLocation(Defending, Digimon(fieldColour, 2, FieldBaseName), Location.BattleArea | Location.TopCard);
        var fieldId = puzzleHandler.CreateCharacterOnField(Defending, baseCardId, Location.BattleArea);
        var topCardId = puzzleHandler.AddCardToLocation(Defending, Digimon(fieldColour, 3, FieldTopName), Location.Hand);
        Assert.True(characterService.AddAsTopCard(fieldId, topCardId));

        var handMaterialId = puzzleHandler.AddCardToLocation(Defending, Digimon(handColour, 3, HandMaterialName), Location.Hand);
        var blastCardId = puzzleHandler.AddCardToLocation(
            Defending, Digimon(Colour.Red, 4, BlastCardName, BlastNumber), Location.Hand);

        var scripts = new Dictionary<string, string> { [BlastNumber] = blastScript };
        GameCardId? watcherCard = null;
        if (withWatcher)
        {
            // A Level 2 watcher that no DNA requirement matches, so it is never one of the materials.
            watcherCard = puzzleHandler.AddCardToLocation(Defending, Digimon(Colour.Green, 2, 30, WatcherNumber), Location.BattleArea | Location.TopCard);
            puzzleHandler.CreateCharacterOnField(Defending, watcherCard.Value, Location.BattleArea);
            scripts[WatcherNumber] = WatcherScript;
        }

        await setup.LuaScriptRuntime.InitialiseAsync(await EmbeddedScripts.ReadAsync("Initialise.lua"), scripts);
        await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(blastCardId, BlastNumber);
        if (watcherCard is { } watcherId)
        {
            await setup.LuaScriptRuntime.RegisterCardAbilitiesAsync(watcherId, WatcherNumber);
        }

        return new Arranged(setup, attackerId, fieldId, handMaterialId, blastCardId);

        static Card Digimon(Colour colour, int level, int name, string setId = "BT1-001") => new()
        {
            SetId = setId, CardType = CardTypes.Digimon, CharacterColour = colour, Level = level, CardName = name, PlayCost = (short) level, Dp = level * 1000,
        };
    }

    /// <summary>
    /// Player 0 declares an attack on player 1, player 1 uses a Counter if one is offered, and then play goes on until player 0 is at an
    /// open game state again (when they pass). Returns how many Counter abilities were offered, and how many times the watcher was offered.
    /// </summary>
    private static async Task<Run> RunAttackAsync(Arranged arranged)
    {
        var setup = arranged.Setup;
        var counterOffers = 0;
        var watcherOffers = 0;

        // The Counter is offered by asking the defending player to choose an ability, and the player may decline it, so it is cancellable.
        // Choosing which triggered ability goes first is also a ChooseAbility prompt, and it is not cancellable, so only a cancellable
        // prompt counts as a Counter offer. Take the first ability either way.
        setup.MockGameMessageService
            .ChooseAbility(Arg.Any<Player>(), Arg.Any<IEnumerable<AbilityId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                if (callInfo.ArgAt<bool>(2))
                {
                    counterOffers++;
                }

                return Task.FromResult<AbilityId?>(callInfo.ArgAt<IEnumerable<AbilityId>>(1).First());
            });

        // Prompts for the one valid character or card are answered with the first option.
        setup.MockGameMessageService
            .ChooseCharacter(Arg.Any<Player>(), Arg.Any<IEnumerable<GameCharacterId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<GameCharacterId?>(callInfo.ArgAt<IEnumerable<GameCharacterId>>(1).First()));
        setup.MockGameMessageService
            .ChooseCard(Arg.Any<Player>(), Arg.Any<IEnumerable<GameCardId>>(), cancellable: Arg.Any<bool>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(callInfo => Task.FromResult<GameCardId?>(callInfo.ArgAt<IEnumerable<GameCardId>>(1).First()));

        // The watcher's optional ability is offered by asking its controller yes or no. Count the offers and decline them.
        setup.MockGameMessageService
            .ChooseYesNo(Arg.Any<Player>(), Arg.Any<int>())
            .Returns(_ =>
            {
                watcherOffers++;
                return Task.FromResult(false);
            });

        // Player 0 attacks the player once, then passes.
        var attacked = false;
        var passed = false;
        setup.MockGameMessageService
            .ChooseOpenGameStateAction(Arg.Any<Player>(), Arg.Any<IEnumerable<IGameStateAction>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var actions = callInfo.ArgAt<IEnumerable<IGameStateAction>>(1).ToList();
                var attack = attacked
                    ? null
                    : actions.OfType<AttackAction>().FirstOrDefault(a => a.AttackerId.Equals(arranged.AttackerId) && a.AttackTargetId is null);
                if (attack is not null)
                {
                    attacked = true;
                    return attack;
                }

                passed = attacked;
                return actions.OfType<PassTurnAction>().First();
            });

        for (var i = 0; i < 80 && !passed; i++)
        {
            await setup.PuzzleHandler.HandleAsync();
        }

        Assert.True(attacked, "Player 0's attack on the player should have been offered and declared.");
        Assert.True(passed, "The game should have returned to player 0 at an open state after the attack.");
        return new Run(counterOffers, watcherOffers);
    }
}
