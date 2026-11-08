namespace DCLib.Core.Rules.AtomicActions.Move;

using AbilityActivationService.Activate;
using Abstractions.Exceptions;
using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Rules.AbilityStateServices.AppliedEffect;
using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.AbilityStateServices.TriggeredAbilityStack;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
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
internal sealed class MoveZoneService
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
    
    public bool AddCardToCharacterTopCard(GameCard gameCard, GameCharacter gameCharacter)
    {
        var topCard = gameCardRepository.Get(gameCharacter.TopCard)
            ?? throw new NullReferenceException($"Top card {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was invalid.");
        
        // Check that neither card is a Token.
        if ((topCard.CardData.CardType | gameCard.CardData.CardType).HasFlag(CardTypes.Token))
        {
            return false;
        }

        // If the card is not moving between the same character, then we need to fire off all LeaveZone reset events.
        var existingCharacter = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId)?.CharacterIdentifier;
        if (existingCharacter is null || existingCharacter.Value != gameCharacter.CharacterIdentifier)
        {
            resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
            gameCardRepository.ResetFieldId(gameCard.GlobalId);
            cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        }

        // Attempt to add the card to the character's top card stack. If this fails, then the card should not be moved, and the character should not be updated.
        var result = gameCharacterRepository.AddTopCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId);
        if (!result)
        {
            return false;
        }
        
        // Update the card locations to be the same as the character's location, with the appropriate flags for top card and digivolution card.
        // Don't use the private helper methods, as there are no special rules that would prevent this action.
        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        MoveCard(topCard.GlobalId, characterLocation | Location.DigivolutionCard);
        var moved = MoveCard(gameCard.GlobalId, characterLocation | Location.TopCard);
        RefreshAppliedEffects();
        return moved;
    }

    /// <summary>
    /// Moves a card underneath a character's existing digivolution stack and refreshes applied effects.
    /// </summary>
    /// <param name="gameCard">The card to add to the character's stack.</param>
    /// <param name="gameCharacter">The character receiving the card.</param>
    /// <returns>Whether the card was successfully added.</returns>
    public bool AddCardToCharacterBottomDigivolutionCard(GameCard gameCard, GameCharacter gameCharacter)
    {
        var topCard = gameCardRepository.Get(gameCharacter.TopCard)
            ?? throw new NullReferenceException($"Top card {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was invalid.");

        if ((topCard.CardData.CardType | gameCard.CardData.CardType).HasFlag(CardTypes.Token))
        {
            return false;
        }

        var existingCharacter = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId)?.CharacterIdentifier;
        if (existingCharacter is null || existingCharacter.Value != gameCharacter.CharacterIdentifier)
        {
            resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
            gameCardRepository.ResetFieldId(gameCard.GlobalId);
            cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        }

        if (!gameCharacterRepository.AddBottomDigivolutionCard(gameCharacter.CharacterIdentifier, gameCard.GlobalId))
        {
            return false;
        }

        var characterLocation = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier);
        var moved = MoveCard(gameCard.GlobalId, characterLocation | Location.DigivolutionCard);
        RefreshAppliedEffects();
        return moved;
    }

    public int AddToHand(IEnumerable<GameCard> cardsToReturn, Reason eventReason = Reason.None)
    {
        var successfullyMoved = cardsToReturn.Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Hand)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token);
        
        var movedCards = successfullyMoved.Select(mr => mr.GameCard.GlobalId);
        cardsMovedSinceLastStackResolved.AddRange(movedCards);
        RefreshAppliedEffects();

        return successfullyMoved.Count();

        // TODO: Trigger events fired from adding to hand.
        // TODO: Reset with ResetEvent.LeaveZone for all cards trashed. This must be done *after* triggering effects.
    }

    /// <summary>
    /// Places a card into its controller's security stack at <paramref name="index"/>.
    /// </summary>
    /// <remarks>
    /// If the card is a character's top card and the character has digivolution cards, the next card becomes the character's top card
    /// and the character stays on the field. A character's only card cannot be moved this way. Fires <see cref="TriggerEvent.SecurityAdded"/>
    /// once the card has moved. No interrupt window is opened yet, so effects cannot replace this move.
    /// </remarks>
    /// <param name="gameCard">The card to place in security.</param>
    /// <param name="index">0 is the top of the stack; a negative number or one past the end is the bottom.</param>
    /// <param name="eventReason">The reason for the move. If none, the currently activating ability's reason is used.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>True if the card was placed in security.</returns>
    public async Task<bool> AddCardToSecurity(GameCard gameCard, int index, Reason eventReason, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var securityEvent = new EventProperties
        {
            EventReason = eventReason > Reason.None ? eventReason : reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [gameCard.GlobalId],
            TargetCharacters = [],
            TargetPlayer = gameFieldRepository.GetCardController(gameCard.GlobalId),
            TriggerEvent = TriggerEvent.SecurityAdded,
        };

        // An effect that stops the card moving to security wins. Check before any state is written.
        // TODO: Decide whether ImmuneToEffect on the card's character should also stop a move caused by an effect.
        if (!CanCardBeAffectedByAction(gameCard, securityEvent, AppliedEffect.CannotMoveToSecurity))
        {
            return false;
        }

        var character = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId);
        bool moved;
        if (character is not null && character.TopCard == gameCard.GlobalId)
        {
            // Taking the top card of a stack reveals the next card and the character stays on the field.
            // A character's only card cannot leave without the character leaving, which is not what this action does.
            if (character.DigivolutionCards.Count == 0)
            {
                return false;
            }

            var characterLocation = gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & Location.Field;
            var removedTopCard = gameCharacterRepository.RemoveTopCard(character.CharacterIdentifier);
            if (removedTopCard is null)
            {
                return false;
            }

            // The card that was the first digivolution card is now the top card of the stack.
            var newTopCard = gameCharacterRepository.GetTopCard(character.CharacterIdentifier)
                ?? throw new InvalidGameStateException($"Character {character.CharacterIdentifier} has no top card after its top card was removed.");
            MoveCard(newTopCard, characterLocation | Location.TopCard);

            moved = MoveCard(removedTopCard.Value, Location.Security, index);
            resetService.ResetEventForCards([removedTopCard.Value], ResetEvent.LeaveZone);
        }
        else
        {
            moved = MoveCardBetweenZones(gameCard, Location.Security, index) is MovedStatus.Moved or MovedStatus.Token;
        }

        if (!moved)
        {
            return false;
        }

        cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        RefreshAppliedEffects();
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(securityEvent);
        return true;
    }

    /// <summary>
    /// Prevents a character's deletion while the deletion's interrupt window is open.
    /// </summary>
    /// <param name="character">The character that is about to be deleted.</param>
    /// <returns>True if the deletion was prevented for the character; false if no deletion window is open or it was already prevented.</returns>
    public bool PreventDeletion(GameCharacterId character) =>
        interruptiveHandler.CancelInterruptingEventForTarget(TriggerEvent.Deleted, character);

    /// <summary>
    /// A method for used for creating and hatching characters from a card, and placing them onto the field.
    /// It doesn't enforce any additional rules beyond the moving of zones.
    /// </summary>
    /// <param name="gameCard">The card to create a character from.</param>
    /// <param name="toField">The player whose field to create the character on.</param>
    /// <param name="location">The location to create the character.</param>
    /// <returns>The character that was created from the card.</returns>
    public GameCharacter? CreateCharacter(GameCard gameCard, Player toField, Location location)
    {
        var character = gameCharacterRepository.Create(gameCard.GlobalId);
        gameFieldRepository.AddCharacter(toField, character.CharacterIdentifier, location);
        var card = gameCardRepository.Get(gameCard.GlobalId)
                   ?? throw new InvalidGameStateException($"Card with id {gameCard.GlobalId} not found when creating character {character.CharacterIdentifier}.");
        MoveCardBetweenZones(card, location | Location.TopCard);
        cardsMovedSinceLastStackResolved.Add(gameCard.GlobalId);
        resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
        RefreshAppliedEffects();
        return character;
    }

    public int ClearSavedRemovedCharacters()
    {
        var attackState = gameStateRepository.GetAttackState();
        var removedCharacters = gameFieldRepository.ClearRemovedCharacters()
            .Where(RemoveCharacter);
        
        resetService.ResetEventForCharacters(removedCharacters, ResetEvent.LeaveZoneStackResolved);
        resetService.ResetEventForCards(cardsMovedSinceLastStackResolved, ResetEvent.LeaveZoneStackResolved);
        
        return removedCharacters.Count();

        bool RemoveCharacter(GameCharacterId gameCharacterId)
        {
            var result = gameCharacterRepository.Remove(gameCharacterId);
            if (!result || attackState is null)
            {
                return result;
            }

            if (attackState.Attacker == gameCharacterId)
            {
                attackState.Attacker = null;
            }

            if (attackState.Target == gameCharacterId)
            {
                attackState.Target = null;
            }

            return result;
        }
    }

    public async Task<int> DeleteCharacters(IEnumerable<GameCharacter> gameCharacters, Reason eventReason, CancellationToken cancellationToken = default)
    {
        // Build event properties from activating ability
        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var compiledReason = (eventReason > Reason.None ? eventReason : reason) | Reason.Deleted;
        var initialEvent = new EventProperties
        {
            EventReason = compiledReason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [],
            TargetCharacters = gameCharacters.Select(c => c.CharacterIdentifier),
            TargetPlayer = null,
            TriggerEvent = TriggerEvent.Deleted,
        };
        
        // Remove characters that cannot be deleted, leave the field, or are immune to the effect.
        gameCharacters = gameCharacters.Where(c => CanBeAffectedByAction(c, initialEvent, AppliedEffect.CannotDelete, AppliedEffect.CannotLeaveField));
        var filteredEvent = initialEvent with { TargetCharacters = gameCharacters.Select(c => c.CharacterIdentifier).ToList() };
        
        // Trigger interruptive effects and resolve the result of the interruption.
        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(filteredEvent, cancellationToken);
        if (interruptResult.CancelAction)
        {
            // As the entire action was cancelled, nothing happens.
            return 0;
        }
        
        if (interruptResult.CancelledOnCharacters.Count > 0)
        {
            // If some characters were cancelled, then we should only delete the remaining characters.
            gameCharacters = gameCharacters.ExceptBy(interruptResult.CancelledOnCharacters, c => c.CharacterIdentifier);
            filteredEvent = filteredEvent with { TargetCharacters = gameCharacters.Select(c => c.CharacterIdentifier) };
        }
        
        // Perform Deletion of the Character(s).
        var results = gameCharacters.Select(c => (GameCharacter: c, Result: TrashCharacter(c))) 
            .Where(r => r.Result)
            .ToList();
        resetService.ResetEventForCharacters(results.Select(r => r.GameCharacter.CharacterIdentifier), ResetEvent.LeaveZone);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEvent);
        return results.Count();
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

    public int LinkCardsToCharacter(IEnumerable<GameCard> cardsToLink, GameCharacter character)
    {
        // Do not trigger 'when linked' effects because, that should be done via the procedure instead.
        var characterLocation = gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier);
        var count = 0;
        foreach (var card in cardsToLink)
        {
            var result = MoveCardBetweenZones(card, Location.LinkedCard | characterLocation);
            if (result is MovedStatus.Moved)
            {
                // Only increment the count if the card was moved, and not a Token because Token cards cannot be linked.
                gameCharacterRepository.AddLinkedCard(character.CharacterIdentifier, card.GlobalId);
                count++;
            }
        }

        return count;
    }
    
    public GameCharacter MergeCharacters(GameCharacter topCharacter, GameCharacter bottomCharacter, Location location)
    {
        // For DNA Digivolution only.
        // TODO: Implement DNA Digivolution for merging characters.
        return topCharacter;
    }

    public int TrashCards(IEnumerable<GameCard> cardsToTrash, Reason eventReason = Reason.None)
    {
        var successfullyMoved = cardsToTrash.Select(c => (GameCard: c, MovedResult: MoveCardBetweenZones(c, Location.Trash)))
            .Where(mr => mr.MovedResult is MovedStatus.Moved or MovedStatus.Token);

        var movedCards = successfullyMoved.Select(mr => mr.GameCard.GlobalId);
        cardsMovedSinceLastStackResolved.AddRange(movedCards);
        RefreshAppliedEffects();

        return successfullyMoved.Count();

        // TODO: Trigger events fired from sending to trash.
        // TODO: Reset with ResetEvent.LeaveZone for all cards trashed. This must be done *after* triggering effects.
    }

    public bool TrashCharacter(GameCharacter character) =>
        MoveCharacterOutOfField(character, Location.Trash) is MovedStatus.Moved or MovedStatus.Token;

    /// <summary>
    /// Creates a token card and places it at a specific location on the field.
    /// </summary>
    /// <param name="player">The player who owns the token.</param>
    /// <param name="card">The card data to create the token from.</param>
    /// <param name="location">The location to place the token.</param>
    /// <returns>The created token's field id.</returns>
    public GameCardId CreateCard(Player player, Card card, Location location)
    {
        var gameCard = gameCardRepository.Add(card, player);
        gameFieldRepository.AddCard(player, gameCard.GlobalId, location);
        return gameCard.GlobalId;
    }
    
    private bool CanCardBeAffectedByAction(GameCard card, EventProperties eventProperties, params AppliedEffect[] appliedEffectsToCheck)
    {
        var appliedEffects = appliedEffectService.GetAppliedEffectsForCard(card.GlobalId, appliedEffectsToCheck);

        // As with characters: these are negating-style effects, where a value of 1 invalidates the action.
        return appliedEffects.All(a =>
        {
            var resolvedValue = appliedEffectService.GetAbilityValue(
                a,
                card.GlobalId,
                null,
                null,
                eventProperties.ReasonAbility,
                eventProperties.EventReason);
            return resolvedValue is null or 0;
        });
    }

    private bool CanBeAffectedByAction(GameCharacter c, EventProperties eventProperties, params AppliedEffect[] additionalAppliedEffects)
    {
        // Check that the character has no applied effects that would prevent a Deletion from happening.
        if (eventProperties.EventReason.HasFlag(Reason.Effect))
        {
            additionalAppliedEffects = [.. additionalAppliedEffects, AppliedEffect.ImmuneToEffect];
        }
        
        var appliedEffects = appliedEffectService.GetAppliedEffectsForCharacter(
            c.CharacterIdentifier,
            additionalAppliedEffects);
        
        // The listed applied effects evaluated should inherently be negating-style (prevention) effects, meaning a value of 1 means that it invalidates the action.
        // If there are no elements, or all elements evaluate to 0 (ignored by effect) then the action is allowed.
        return !appliedEffects.Any() || appliedEffects.All(a =>
        {
            var resolvedValue = appliedEffectService.GetAbilityValue(
                a,
                null,
                c.CharacterIdentifier,
                null,
                eventProperties.ReasonAbility,
                eventProperties.EventReason);
            return resolvedValue is null or 0;
        });
    }

    /// <summary>
    /// Moves a card between zones.
    /// </summary>
    /// <param name="gameCard">The card to move between zones.</param>
    /// <param name="newLocation">The location to move the card to.</param>
    /// <returns>If the card was successfully moved.</returns>
    private MovedStatus MoveCardBetweenZones(GameCard gameCard, Location newLocation, int? securityIndex = null)
    {
        // If it's a Token, it should be removed from the field instead of moving to a new location.
        // It is still treated as having moved to that zone.
        if (gameCard.CardData.CardType.HasFlag(CardTypes.Token))
        {
            return RemoveCardFromField(gameCard.GlobalId)
                ? MovedStatus.Token
                : MovedStatus.NotMoved;
        }
        
        // If the card is the top card of its stack with no digivolution cards, it cannot be moved.
        var character = gameCharacterRepository.GetCharacterFromCard(gameCard.GlobalId);
        var characterLocation = character is not null
            // If the character is already removed, the card can be moved and we can ignore any character-specific interactions in this process.
            ? gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier) & Location.Field
            : (Location?) null;
        if (character?.TopCard == gameCard.GlobalId && character.DigivolutionCards.Count == 0 && characterLocation is not Location.Unknown)
        {
            return MovedStatus.NotMoved;
        }

        // Check that the card was moved, if it wasn't then we couldn't do anything.
        var result = MoveCard(gameCard.GlobalId, newLocation, securityIndex)
            ? MovedStatus.Moved
            : MovedStatus.NotMoved;
        if (result is MovedStatus.NotMoved || character is null)
        {
            return result;
        }

        // If the card currently belongs to a character, we need to remove it from the character.
        if (characterLocation is not Location.Unknown)
        {
            if (character.TopCard == gameCard.GlobalId)
            {
                // As the MoveCharacterOutOfField method does not call this method, it is safe to simply remove the character
                // from the game. As if a character is already removed, this is a repeated call to move the card again.
                gameCharacterRepository.Remove(character.CharacterIdentifier);
            }
            else if (character.DigivolutionCards.Contains(gameCard.GlobalId))
            {
                gameCharacterRepository.RemoveDigivolutionCard(character.CharacterIdentifier, gameCard.GlobalId);
            }
            else if (character.LinkedCards.Contains(gameCard.GlobalId))
            {
                gameCharacterRepository.RemoveLinkedCard(character.CharacterIdentifier, gameCard.GlobalId);
            }
        }
        
        // Reset the field identifier and trigger reset events.
        resetService.ResetEventForCards([gameCard.GlobalId], ResetEvent.LeaveZone);
        gameCardRepository.ResetFieldId(gameCard.GlobalId);

        return result;
    }

    /// <summary>
    /// Moves a character between the battle area and breeding area, including its stack, and refreshes applied effects.
    /// </summary>
    /// <param name="gameCharacter">The character to move.</param>
    /// <param name="newLocation">The destination field location.</param>
    /// <returns>Whether the character was successfully moved.</returns>
    public bool MoveCharacterBetweenField(GameCharacter gameCharacter, Location newLocation)
    {
        // Make sure that newLocation is either the battle area or breeding area, as those are the only two valid locations for this method.
        newLocation &= Location.Field;
        var result = gameFieldRepository.MoveCharacter(gameCharacter.CharacterIdentifier, newLocation);
        
        // If the character wasn't moved, then the rest of the cards in the stack should not be moved either.
        if (!result)
        {
            return result;
        }

        // Update all cards as part of the Game Character's stack as well, as they are considered to be moving with the character.
        // Update the location of the top card.
        MoveCard(gameCharacter.TopCard, newLocation | Location.TopCard);
            
        // Update the location of the digivolution cards.
        foreach (var card in gameCharacter.DigivolutionCards)
        {
            MoveCard(card, newLocation | Location.DigivolutionCard);
        }
            
        // Update the location of the linked cards.
        foreach (var card in gameCharacter.LinkedCards)
        {
            MoveCard(card, newLocation | Location.LinkedCard);
        }

        RefreshAppliedEffects();
        return result;
    }

    /// <summary>
    /// Moves a character out of the battle area or breeding area.
    /// </summary>
    /// <param name="gameCharacter">The game character to move out of the battle area.</param>
    /// <param name="newLocation"></param>
    /// <returns></returns>
    private MovedStatus MoveCharacterOutOfField(GameCharacter gameCharacter, Location newLocation)
    {
        // Move the top card to the designated zone first.
        var topCard = gameCardRepository.Get(gameCharacter.TopCard)
            ?? throw new NullReferenceException($"Top card with id {gameCharacter.TopCard} not found for character {gameCharacter.CharacterIdentifier}. Character was in an invalid state.");
        
        // If the top card is a token, then we should remove it from the game instead of moving it to the new location.
        var isToken = topCard.CardData.CardType.HasFlag(CardTypes.Token);
        var result = isToken
            ? RemoveCardFromField(topCard.GlobalId)
            : MoveCard(topCard.GlobalId, newLocation);

        // If it wasn't removed or moved, then the character is still considered to not have moved, and the rest of the cards in the stack should not be moved either.
        if (!result)
        {
            return MovedStatus.NotMoved;
        }
        
        // Move the character to a limbo zone, so we can save the state of the character until we clean it up
        // before reaching an open game state.
        var newCharacterLocation = isToken ? Location.Removed : Location.Removed | newLocation;
        gameFieldRepository.MoveCharacter(gameCharacter.CharacterIdentifier, newCharacterLocation);

        // Move all other cards in the stack to the trash.
        var trashedCards = new List<GameCardId>();
        var leftCards = new List<GameCardId>();
        foreach (var card in gameCharacter.AllCards.ToArray())
        {
            if (card == topCard.GlobalId)
            {
                // Skip the top card, as it's already been moved.
                continue;
            }

            var gameCard = gameCardRepository.Get(card)
                ?? throw new NullReferenceException($"Card with id {card} not found for character {gameCharacter.CharacterIdentifier}.");
            var moved = MoveCardBetweenZones(gameCard, Location.Trash);
            switch (moved)
            {
                case MovedStatus.NotMoved:
                    continue;
                case MovedStatus.Moved:
                    trashedCards.Add(card);
                    leftCards.Add(card);
                    break;
                case MovedStatus.Token:
                    leftCards.Add(card);
                    break;
                default:
                    throw new NotSupportedException($"MovedStatus '{moved}' is not supported.");
            }
        }

        if (trashedCards.Count > 0)
        {
            // TODO: Trigger events from sending to trash, with a reason of rule.
        }

        RefreshAppliedEffects();

        // The top card is only cared about for the final result.
        return isToken ? MovedStatus.Token : MovedStatus.Moved;
    }

    private bool MoveCard(GameCardId cardId, Location newLocation, int? securityIndex = null)
    {
        var oldLocation = gameFieldRepository.GetCardLocation(cardId);
        var moved = securityIndex is { } index && (newLocation & ~Location.Field) == Location.Security
            ? gameFieldRepository.MoveCardToSecurity(cardId, index)
            : gameFieldRepository.MoveCard(cardId, newLocation);
        if (!moved)
        {
            return false;
        }

        if (GetZone(oldLocation) != GetZone(newLocation)
            && !gameCardRepository.ResetFieldId(cardId))
        {
            throw new InvalidGameOperationException($"Could not reset the field identifier for card {cardId} after moving it.");
        }

        return true;
    }

    private bool RemoveCardFromField(GameCardId cardId)
    {
        if (!gameFieldRepository.RemoveCard(cardId))
        {
            return false;
        }

        if (!gameCardRepository.ResetFieldId(cardId))
        {
            throw new InvalidGameOperationException($"Could not reset the field identifier for card {cardId} after removing it.");
        }

        return true;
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

    private async Task TriggerAbilitiesAndUpdateGameState(EventProperties eventProperties)
    {
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(eventProperties);
    }
}