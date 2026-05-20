namespace DCLib.Core.Rules.Services;

using Abstractions.Types;
using Data;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.CardService;
using Repositories.AbilityRepository;
using Repositories.GameCardRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal sealed class CardService : ICardService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public CardService(
        IAbilityRepository abilityRepository,
        IGameCardRepository gameCardRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.abilityRepository = abilityRepository;
        this.gameCardRepository = gameCardRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }
    
    public GameCardId CreateToken(Player player, Card card, Location location)
    {
        var gameCard = gameCardRepository.Add(card, player);
        gameFieldRepository.AddCard(player, gameCard.FieldId, location);
        return gameCard.FieldId;
    }

    public IList<AbilityId> GetContinuousAbilitiesWithAppliedEffect(GameCardId gameCardId, AppliedEffect appliedEffect, Reason reasonModifier = Reason.None)
    {
        return abilityRepository.GetContinuousAbilities()
            // Check that the continuous ability is of the applied effect.
            .Where(ability => ability.Effect == appliedEffect)
            // Check that the continuous ability is applied to the card.
            .Where(ability => ability.Handler.Match(
                c => c == gameCardId,
                _ => false,
                _ => false))
            // Check that its continuous condition is fulfilled. Continuous ability conditions do not have targets, such conditions should be fulfilled in the Value.
            .Where(ability => ability.Condition(
                ability.AbilityIdentifier,
                GetController(gameCardId),
                [],
                [],
                null,
                null,
                null,
                null))
            // Check that a continuous ability is of a particular reason modifier. Used for checking rule check reason overrides, such as Iceclad (battle),
            // App Fuse (digivolve), DNA Digivolution (digivolve), and Burst Digivolve (digivolve)
            .Where(ability => reasonModifier == Reason.None || (ability.ReasonModifier & (ulong) reasonModifier) > 0)
            // Select only the ability id.
            .Select(ability => ability.AbilityIdentifier)
            .ToList();
    }

    public int GetCardMemoryCost(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.Cost ?? -1;
    }

    public int? GetCardName(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.CardName;
    }

    public string? GetCardSetId(GameCardId gameCardId)
    {
        return gameCardRepository.Get(gameCardId)?.CardData.SetId;
    }

    public Player GetController(GameCardId gameCardId)
    {
        return gameFieldRepository.GetCardController(gameCardId) 
               ?? throw new InvalidOperationException($"Card {gameCardId} does not have a controller.");
    }

    public IList<AbilityId> GetDigivolutionConditions(GameCardId gameCardId, Reason reasonModifier)
    {
        return GetContinuousAbilitiesWithAppliedEffect(gameCardId, AppliedEffect.Digivolve, reasonModifier);
    }

    public bool CardIsDigivolveable(GameCardId gameCardId)
    {
        // TODO: Temporarily, always return true as the condition for it to not be digivolveable is that it has an effect that prevents it from digivolving,
        // and we haven't implemented any such effects yet.
        return GetContinuousAbilitiesWithAppliedEffect(gameCardId, AppliedEffect.Digivolve).Count > 0;
    }

    public bool CardIsPlayable(GameCardId gameCardId)
    {
        var card = gameCardRepository.Get(gameCardId) ?? throw new InvalidOperationException($"Card was not found for {gameCardId}.");
        var memoryCost = card.CardData.Cost;
        var player = gameFieldRepository.GetCardController(gameCardId) ?? throw new InvalidOperationException($"Card {gameCardId} does not have a controller.");
        return gameStateRepository.CanPayCost(player, memoryCost);
    }
}
