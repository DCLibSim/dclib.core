namespace DCLib.Core.Rules.AtomicActions.Move;

using Abstractions.Services.AbilityService.Models;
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
using DerivedAbilityServices.Activate;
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
    
    public async Task<int> DrawCards(Player player, int number, CancellationToken cancellationToken = default)
    {
        // Enforce legality of drawing cards.
        var cardsToDraw = gameFieldRepository.GetCardsInDeck(player)
            .Where(cardId => !gameFieldRepository.GetCardLocation(cardId).HasFlag(Location.Revealed))
            .Take(number)
            .ToList();

        // If there are no cards to draw, we just skip it.
        if (cardsToDraw.Count == 0)
        {
            return 0;
        }
        
        // As despite the drawing being treated as simultaneous, we draw one at a time meaning if one can't be drawn the next can't be drawn.
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetExecutingReasonProperties();
        var firstToNotDraw = cardsToDraw.FindIndex(c => appliedEffectService.ExistsAppliedEffectForCard(
                c,
                [AppliedEffect.CannotToHand],
                null,
                null,
                reasonPlayer,
                reasonAbility?.AbilityIdentifier,
                reason));

        if (firstToNotDraw is 0)
        {
            return 0;
        }
        else if (firstToNotDraw is > 0)
        {
            // Remove all cards after the first card that cannot be drawn.
            cardsToDraw.RemoveRange(firstToNotDraw, cardsToDraw.Count - firstToNotDraw);
        }

        // Trigger interruptive effects from drawing.
        var eventProperties = new EventProperties
        {
            TriggerEvents = [TriggerEvent.ToHand, TriggerEvent.Draw],
            TargetCards = cardsToDraw,
            TargetCharacters = [],
            TargetPlayer = player,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            EventReason = reason
        };
        
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(eventProperties, cancellationToken);
        if (interruptResult.CancelAction)
        {
            return 0;
        }

        // If drawing was interrupted on a specific card, we stop at that card don't draw any cards after that.
        var interruptStopDrawAt = cardsToDraw.FindIndex(interruptResult.CancelledOnCards.Contains);
        if (interruptStopDrawAt is 0)
        {
            return 0;
        }
        else if (interruptStopDrawAt is > 0)
        {
            // Remove all cards after the first card that cannot be drawn.
            cardsToDraw.RemoveRange(interruptStopDrawAt, cardsToDraw.Count - interruptStopDrawAt);
        }

        // Draw any number of cards from the top of the deck up to number.
        var successfullyMovedCards = cardsToDraw
            .Select(cardId => (GameCardId: cardId, Result: MoveCard(cardId, Location.Hand)))
            .Where(cr => cr.Result)
            .Select(cr => cr.GameCardId)
            .ToList();
        cardsMovedSinceLastStackResolved.AddRange(successfullyMovedCards);

        var filteredEventProperties = eventProperties with { TargetCards = cardsToDraw };
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEventProperties, cancellationToken);
        return successfullyMovedCards.Count;
    }

    /// <summary>
    /// Reveals the specified cards in their current locations without moving them.
    /// </summary>
    /// <param name="cardIds">The cards to reveal.</param>
    /// <returns>The cards newly revealed by this call.</returns>
    public IReadOnlyList<GameCardId> RevealCards(IEnumerable<GameCardId> cardIds)
    {
        var revealedCards = new List<GameCardId>();
        foreach (var cardId in cardIds.Distinct())
        {
            var location = gameFieldRepository.GetCardLocation(cardId);
            if (location is not Location.Unknown
                && !location.HasFlag(Location.Revealed)
                && gameFieldRepository.RevealCard(cardId))
            {
                revealedCards.Add(cardId);
            }
        }

        return revealedCards;
    }

    /// <summary>
    /// Ends the reveal of the specified cards without moving them.
    /// </summary>
    /// <param name="cardIds">The cards whose reveal should end.</param>
    /// <returns>How many cards stopped being revealed. A card that was not revealed is not counted.</returns>
    public int UnrevealCards(IEnumerable<GameCardId> cardIds)
    {
        return cardIds.Count(gameFieldRepository.UnrevealCard);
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