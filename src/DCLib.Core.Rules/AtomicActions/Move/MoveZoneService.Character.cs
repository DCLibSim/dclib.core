namespace DCLib.Core.Rules.AtomicActions.Move;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Data.Types;

internal partial class MoveZoneService
{
    /// <summary>
    /// The calls that have been made against a playing character, in order. While it is playing they only add to the
    /// character. Each one is run again, in full, when the character enters the field.
    /// </summary>
    private readonly Dictionary<GameCharacterId, List<Action>> pendingPlayingOperations = [];

    private void QueuePlayingOperation(GameCharacterId characterId, Action replay)
    {
        if (!pendingPlayingOperations.TryGetValue(characterId, out var operations))
        {
            operations = [];
            pendingPlayingOperations.Add(characterId, operations);
        }

        operations.Add(replay);
    }

    /// <summary>
    /// Runs the calls that were made against a character while it was being played, in the order they were made, now that
    /// it is on the field and they can do everything MoveZoneService normally does for them.
    /// </summary>
    private void CompletePlayingOperations(GameCharacterId characterId)
    {
        if (!pendingPlayingOperations.Remove(characterId, out var operations))
        {
            return;
        }

        foreach (var replay in operations)
        {
            replay();
        }
    }

    /// <summary>
    /// A method for used for creating and hatching characters from a card, and placing them onto the field.
    /// It doesn't enforce any additional rules beyond the moving of zones.
    /// </summary>
    /// <param name="gameCard">The card to create a character from.</param>
    /// <param name="toField">The player whose field to create the character on.</param>
    /// <param name="location">
    /// The location to create the character. If this includes <see cref="Location.Playing"/>, the character is created
    /// in the playing zone: it holds the card as its top card but the card itself is not moved, and keeps its current
    /// location. The rest of the creation runs when <see cref="MoveCharacterBetweenField"/> moves the character onto the
    /// field, after which the calls made against the character while it was playing are run again. Use <see cref="DiscardPlayingCharacters"/> if the play does not go ahead.
    /// </param>
    /// <returns>The character that was created from the card.</returns>
    public GameCharacter CreateCharacter(GameCard gameCard, Player toField, Location location)
    {
        var character = gameCharacterRepository.Create(gameCard.GlobalId);
        gameFieldRepository.AddCharacter(toField, character.CharacterIdentifier, location);
        if (location.HasFlag(Location.Playing))
        {
            // Playing: the character only holds the card. The rest of the creation runs when the character enters the field.
            // The card itself is moved by MoveCharacterBetweenField along with the rest of the stack, so only the
            // bookkeeping is queued here: MoveCardBetweenZones cannot be used, as by then the card may no longer be the top card.
            var cardId = gameCard.GlobalId;
            QueuePlayingOperation(character.CharacterIdentifier, () =>
            {
                cardsMovedSinceLastStackResolved.Add(cardId);
                resetService.ResetEventForCards([cardId], ResetEvent.LeaveZone);
            });
            return character;
        }

        PlaceCreatedCharacterCard(gameCard.GlobalId, character.CharacterIdentifier, location);
        return character;
    }

    private void PlaceCreatedCharacterCard(GameCardId cardId, GameCharacterId characterId, Location location)
    {
        var card = gameCardRepository.Get(cardId)
                   ?? throw new InvalidGameStateException($"Card with id {cardId} not found when creating character {characterId}.");
        MoveCardBetweenZones(card, location | Location.TopCard);
        cardsMovedSinceLastStackResolved.Add(cardId);
        resetService.ResetEventForCards([cardId], ResetEvent.LeaveZone);
    }
    
    /// <summary>
    /// Discards characters that are still in the playing zone because the play did not go ahead (cancelled, or the cost
    /// could not be paid). The calls made against them are dropped without being run, so every card is still where it was.
    /// </summary>
    /// <param name="characters">The playing characters to discard.</param>
    /// <returns>The number of characters discarded.</returns>
    public int DiscardPlayingCharacters(IEnumerable<GameCharacter> characters)
    {
        var discarded = 0;
        foreach (var character in characters.ToArray())
        {
            if (!gameFieldRepository.GetCharacterLocation(character.CharacterIdentifier).HasFlag(Location.Playing))
            {
                // Already entered the field or already discarded.
                continue;
            }

            pendingPlayingOperations.Remove(character.CharacterIdentifier);
            gameFieldRepository.RemoveCharacter(character.CharacterIdentifier);
            gameCharacterRepository.Remove(character.CharacterIdentifier);
            discarded++;
        }

        return discarded;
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
        if (!gameCharacters.Any())
        {
            // No deletions have occurred.
            // TODO: May have to re-check that the characters can be deleted.
            return 0;
        }
        
        var results = gameCharacters.Select(c => (GameCharacter: c, Result: TrashCharacter(c))) 
            .Where(r => r.Result)
            .ToList();
        resetService.ResetEventForCharacters(results.Select(r => r.GameCharacter.CharacterIdentifier), ResetEvent.LeaveZone);
        await triggeredAbilityStackService.AddTriggeredAbilitiesToCluster(filteredEvent, cancellationToken);
        return results.Count();
    }

    public bool TrashCharacter(GameCharacter character) =>
        MoveCharacterOutOfField(character, Location.Trash) is MovedStatus.Moved or MovedStatus.Token;
    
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
    /// Merges one character into another, as one step of DNA Digivolution. The other character leaves the field and its cards go under the
    /// character it merges into.
    /// </summary>
    /// <remarks>
    /// The other character leaving the field is treated like any other character leaving: effects that stop it leaving the field apply,
    /// interrupting abilities can stop it, and its LeaveZone effects are reset. The resulting stack, top to bottom, is the cards the
    /// character already has, then the other character's top card and digivolution cards in their existing order. The other character's
    /// linked cards are linked to the character. This does not pay a cost, check a requirement, or raise an event, and it does not change
    /// whether the character is suspended.
    /// </remarks>
    /// <param name="into">The character that the other one merges into.</param>
    /// <param name="other">The character that leaves the field, whose cards are added under the first.</param>
    /// <param name="cancellationToken">Cancels the interrupt prompts.</param>
    /// <returns>True if merged. False, with nothing changed, if the characters are the same, either has a token, or the other character could not leave the field.</returns>
    public async Task<bool> MergeCharacters(GameCharacter into, GameCharacter other, CancellationToken cancellationToken = default)
    {
        if (into.CharacterIdentifier.Equals(other.CharacterIdentifier))
        {
            return false;
        }

        foreach (var cardId in into.AllCards.Concat(other.AllCards))
        {
            var card = gameCardRepository.Get(cardId);
            if (card is null || card.CardData.CardType.HasFlag(CardTypes.Token))
            {
                return false;
            }
        }

        var (reasonAbility, reasonPlayer, reason) = abilityActivateService.GetCurrentlyActivatingReasonProperties();
        var leaveEvent = new EventProperties
        {
            EventReason = reason,
            ReasonAbility = reasonAbility?.AbilityIdentifier,
            ReasonPlayer = reasonPlayer,
            TargetCards = [],
            TargetCharacters = [other.CharacterIdentifier],
            TargetPlayer = null,
            TriggerEvent = TriggerEvent.None,
        };

        if (!CanBeAffectedByAction(other, leaveEvent, AppliedEffect.CannotLeaveField))
        {
            return false;
        }

        var interruptResult = await interruptiveHandler.TriggerInterruptiveAbilities(leaveEvent, cancellationToken);
        if (interruptResult.CancelAction || interruptResult.CancelledOnCharacters.Contains(other.CharacterIdentifier))
        {
            return false;
        }

        // Interrupts may have changed the stacks, so read both characters again.
        var survivor = gameCharacterRepository.Get(into.CharacterIdentifier);
        var leaving = gameCharacterRepository.Get(other.CharacterIdentifier);
        if (survivor is null || leaving is null)
        {
            return false;
        }

        var stack = new List<GameCardId> { leaving.TopCard };
        stack.AddRange(leaving.DigivolutionCards);
        var linked = leaving.LinkedCards.ToList();

        resetService.ResetEventForCharacters([leaving.CharacterIdentifier], ResetEvent.LeaveZone);
        resetService.ResetEventForCharacters([leaving.CharacterIdentifier], ResetEvent.LeaveZoneStackResolved);

        // Unmaps all of the leaving character's cards, so they can be added to the survivor.
        gameCharacterRepository.Remove(leaving.CharacterIdentifier);
        gameFieldRepository.RemoveCharacter(leaving.CharacterIdentifier);

        foreach (var cardId in stack)
        {
            AddCardToCharacterBottomDigivolutionCard(gameCardRepository.Get(cardId)!, survivor);
        }

        foreach (var cardId in linked)
        {
            gameCharacterRepository.AddLinkedCard(survivor.CharacterIdentifier, cardId);
        }

        return true;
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
        var wasPlaying = gameFieldRepository.GetCharacterLocation(gameCharacter.CharacterIdentifier).HasFlag(Location.Playing);
        var result = gameFieldRepository.MoveCharacter(gameCharacter.CharacterIdentifier, newLocation);
        
        // If the character wasn't moved, then the rest of the cards in the stack should not be moved either.
        if (!result)
        {
            return result;
        }

        if (wasPlaying)
        {
            // The character is no longer playing, so the calls made against it while it was can now do everything they normally do.
            CompletePlayingOperations(gameCharacter.CharacterIdentifier);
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

        // The top card is only cared about for the final result.
        return isToken ? MovedStatus.Token : MovedStatus.Moved;
    }
}