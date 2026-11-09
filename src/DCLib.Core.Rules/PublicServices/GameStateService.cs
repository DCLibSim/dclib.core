namespace DCLib.Core.Rules.PublicServices;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.GameMessageService;
using Abstractions.Services.GameStateService;
using Abstractions.Types;
using AtomicActions.Move;
using BaseQueryServices.Field;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using Repositories.GameStateRepository;

internal sealed class GameStateService : IGameStateService
{
    private readonly IGameMessageService gameMessageService;
    private readonly IGameStateRepository gameStateRepository;
    private readonly MoveZoneService moveZoneService;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;
    private readonly IQueryFieldService queryFieldService;

    public GameStateService(
        IGameMessageService gameMessageService,
        IGameStateRepository gameStateRepository,
        MoveZoneService moveZoneService,
        IQueryCardService queryCardService,
        IQueryCharacterService queryCharacterService,
        IQueryFieldService queryFieldService)
    {
        this.gameMessageService = gameMessageService;
        this.gameStateRepository = gameStateRepository;
        this.moveZoneService = moveZoneService;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
        this.queryFieldService = queryFieldService;
    }

    public Task<int> DeleteCharacters(IEnumerable<GameCharacterId> characters, Reason reason, CancellationToken cancellationToken = default)
    {
        var charactersList = characters
            .Select(queryCharacterService.GetCharacter) 
            .ToList();
        return moveZoneService.DeleteCharacters(charactersList, reason, cancellationToken);
    }

    public async Task<int> AddSecurity(IReadOnlyList<GameCardId> cards, Player player, Reason reason, int index = 0, CancellationToken cancellationToken = default)
    {
        var gameCards = cards.Select(queryCardService.GetCardById).ToList();
        if (gameCards.FirstOrDefault(c => queryCardService.GetController(c) != player) is { } otherCard)
        {
            // The field repository moves a card within its controller's field only.
            throw new InvalidGameOperationException($"Card {otherCard.GlobalId} cannot be added to {player}'s security: it is controlled by another player.");
        }

        var placed = 0;
        foreach (var gameCard in gameCards)
        {
            // A negative index means the bottom, so every card goes there. Otherwise the cards keep their order from the index on.
            var cardIndex = index < 0 ? index : index + placed;
            if (await moveZoneService.AddCardToSecurity(gameCard, cardIndex, reason, cancellationToken))
            {
                placed++;
            }
        }

        return placed;
    }

    public bool PreventDeletion(GameCharacterId character) => moveZoneService.PreventDeletion(character);

    public async Task<IReadOnlyList<GameCharacterId>> SelectTargetCharacter(
        Player player,
        Func<GameCharacterId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        int min,
        int max,
        IReadOnlyList<GameCharacterId> exclude,
        CancellationToken cancellationToken = default)
    {
        var selectableCharacters = queryFieldService.GetMatchingCharacters(
            player,
            playerLocation,
            opponentLocation,
            (character) => filterFunc(character.CharacterIdentifier),
            exclude)
            .Select(c => c.CharacterIdentifier)
            .ToList(); // Materialise once: the filter is a Lua callback and must not be re-run on every enumeration.
        if (selectableCharacters.Count < min)
        {
            throw new InvalidOperationException($"Not enough characters to select. Minimum required: {min}, available: {selectableCharacters.Count}");
        }
        
        if (selectableCharacters.Count == min)
        {
            return selectableCharacters.AsReadOnly();
        }
        
        var selectedCharacters = new List<GameCharacterId>();
        for (var i = 0; i < Math.Min(max, selectableCharacters.Count); i++)
        {
            var selectedCharacter = await gameMessageService.ChooseCharacter(
                player,
                selectableCharacters.Except(selectedCharacters).ToList(),
                i >= min,
                cancellationToken);

            if (selectedCharacter is null)
            {
                break;
            }
            
            selectedCharacters.Add(selectedCharacter.Value);
        }
        
        return selectedCharacters.AsReadOnly();
    }

    public async Task<IReadOnlyList<GameCardId>> SelectTargetCard(
        Player player,
        Func<GameCardId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        int min,
        int max,
        IReadOnlyList<GameCardId> exclude,
        CancellationToken cancellationToken = default)
    {
        var selectableCards = GetMatchingCards(player, filterFunc, playerLocation, opponentLocation, exclude).ToList();
        if (selectableCards.Count < min)
        {
            throw new InvalidOperationException($"Not enough cards to select. Minimum required: {min}, available: {selectableCards.Count}");
        }

        if (selectableCards.Count == min)
        {
            return selectableCards.AsReadOnly();
        }

        var selectedCards = new List<GameCardId>();
        for (var i = 0; i < Math.Min(max, selectableCards.Count); i++)
        {
            var selectedCard = await gameMessageService.ChooseCard(
                player,
                selectableCards.Except(selectedCards).ToList(),
                i >= min,
                cancellationToken);

            if (selectedCard is null)
            {
                break;
            }

            selectedCards.Add(selectedCard.Value);
        }

        return selectedCards.AsReadOnly();
    }

    public IReadOnlyList<GameCharacterId> GetMatchingCharacters(
        Player player,
        Func<GameCharacterId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        IReadOnlyList<GameCharacterId> exclude)
    {
        // Materialised once: the filter is a Lua callback and must run while the calling script is still inside this call.
        return queryFieldService.GetMatchingCharacters(
                player,
                playerLocation,
                opponentLocation,
                character => filterFunc(character.CharacterIdentifier),
                exclude)
            .Select(c => c.CharacterIdentifier)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<GameCardId> GetMatchingCards(
        Player player,
        Func<GameCardId, bool> filterFunc,
        Location playerLocation,
        Location opponentLocation,
        IReadOnlyList<GameCardId> exclude)
    {
        return queryFieldService.GetMatchingCards(
                player,
                playerLocation,
                opponentLocation,
                card => filterFunc(card.GlobalId),
                exclude)
            .Select(c => c.GlobalId)
            .ToList()
            .AsReadOnly();
    }

    public TurnPhase GetTurnPhase() => gameStateRepository.GetTurnPhase();
}