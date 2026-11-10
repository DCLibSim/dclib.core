namespace DCLib.Core.Rules.AtomicActions.Move;

using AbilityActivationService.Activate;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.DerivedQueryServices.Characters;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateRepository;
using InterruptiveHandler;

/// <summary>
/// A set of atomic actions related to moving cards between zones, and the rules related to that.
/// </summary>
internal partial class MoveZoneService
{
    /// <summary>
    /// A private enumeration for determining the result of moving a card.
    /// Used only internally for checking triggers and cost fulfilment.
    /// </summary>
    private enum MovedStatus
    {
        /// <summary>
        /// The card was not moved, either because the move was illegal.
        /// </summary>
        NotMoved = 0,
        /// <summary>
        /// The card was successfully moved.
        /// </summary>
        Moved = 1,
        /// <summary>
        /// The token has been removed from the game entirely.
        /// </summary>
        Token = 2,
    }

    private readonly IAppliedEffectService appliedEffectService;
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;
    private readonly IInterruptiveHandler interruptiveHandler;
    private readonly IQueryCharacterService characterService;
    private readonly IResetService resetService;
    private readonly ITriggeredAbilityStackService triggeredAbilityStackService;

    private readonly List<GameCardId> cardsMovedSinceLastStackResolved = new();

    public MoveZoneService(
        IAppliedEffectService appliedEffectService,
        IAbilityActivateService abilityActivateService,
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository,
        IInterruptiveHandler interruptiveHandler,
        IQueryCharacterService characterService,
        IResetService resetService,
        ITriggeredAbilityStackService triggeredAbilityStackService)
    {
        this.appliedEffectService = appliedEffectService;
        this.abilityActivateService = abilityActivateService;
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
        this.interruptiveHandler = interruptiveHandler;
        this.characterService = characterService;
        this.resetService = resetService;
        this.triggeredAbilityStackService = triggeredAbilityStackService;
    }

    public bool DigivolveCharacter(GameCharacter gameCharacter, GameCard gameCard)
    {
        return AddCardToCharacterTopCard(gameCard, gameCharacter);
    }
    
    public int DrawCards(Player player, int number)
    {
        // Enforce legality of drawing cards.

        // Draw any number of cards from the top of the deck up to number.
        var topCards = gameFieldRepository.GetCardsInDeck(player).Take(number);
        var moved = topCards.Select(c => (GameCardId: c, Result: MoveCard(c, Location.Hand)));

        var successfullyMovedCards = moved
            .Where(cr => cr.Result)
            .Select(cr => cr.GameCardId);
        cardsMovedSinceLastStackResolved.AddRange(successfullyMovedCards);
        RefreshAppliedEffects();
        return successfullyMovedCards.Count();
        
        // TODO: Trigger events fired from drawing cards.
    }

    private void RefreshAppliedEffects()
    {
        appliedEffectService.GetActiveContinuousAbilities();
    }

    private static Location GetZone(Location location)
    {
        if ((location & Location.Field) > Location.Unknown)
        {
            return Location.Field;
        }

        return location & ~(Location.Character | Location.Field);
    }
}