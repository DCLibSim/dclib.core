namespace DCLib.Core.Rules.DerivedAbilityServices.GrantedRegistration;

using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Data.Types;
using DerivedQueryServices.Cards;
using DerivedQueryServices.Characters;
using Models;
using Repositories.AbilityRepository;

internal sealed class AbilityGrantRegistrationService : IAbilityGrantRegistrationService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IQueryCardService queryCardService;
    private readonly IQueryCharacterService queryCharacterService;

    public AbilityGrantRegistrationService(IAbilityRepository abilityRepository, IQueryCardService queryCardService, IQueryCharacterService queryCharacterService)
    {
        this.abilityRepository = abilityRepository;
        this.queryCardService = queryCardService;
        this.queryCharacterService = queryCharacterService;
    }

    public CardTypes GetSourceCardTypes(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return cachedDetails.CardType;
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match(
            cdId =>
            {
                // As it's a card, we  need to get the card's card types from the query card service.
                // TODO: Make sure all the properties are being retrieved from the query card service instead of grabbed directly.
                var card = queryCardService.GetCardById(cdId);
                return card.CardData.CardType;
            },
            chId =>
            {
                // As it's a character, we need to get the character's card types from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                return queryCharacterService.GetCardTypes(character);
            },
            _ => CardTypes.Unknown);
    }

    public Colour GetSourceColour(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return cachedDetails.Colour;
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match(
            cdId =>
            {
                // As it's a card, we  need to get the card's colour from the card data.
                // TODO: Make sure all the properties are being retrieved from the query card service instead of grabbed directly.
                var card = queryCardService.GetCardById(cdId);
                return card.CardData.Colour;
            },
            chId =>
            {
                // As it's a character, we need to get the character's colour from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                return queryCharacterService.GetColour(character);
            },
            _ => Colour.None);
    }

    public int? GetSourceLevel(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return cachedDetails.Level;
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match(
            cdId =>
            {
                // As it's a card, we  need to get the card's level from the card data.
                // TODO: Make sure all the properties are being retrieved from the query card service instead of grabbed directly.
                var card = queryCardService.GetCardById(cdId);
                return card.CardData.Level > 0 ? card.CardData.Level : null;
            },
            chId =>
            {
                // As it's a character, we need to get the character's level from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                return queryCharacterService.GetLevel(character);
            },
            _ => null);
    }

    public int? GetSourceDp(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return cachedDetails.Dp;
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match<int?>(
            cdId =>
            {
                // As it's a card, we  need to get the card's DP from the card data.
                // TODO: Make sure all the properties are being retrieved from the query card service instead of grabbed directly.
                var card = queryCardService.GetCardById(cdId);
                return card.CardData.DP >= 0 ? card.CardData.DP : null;
            },
            chId =>
            {
                // As it's a character, we need to get the character's DP from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                var dp = queryCharacterService.GetDp(character);
                return dp >= 0 ? dp : null;
            },
            _ => null);
    }

    public HashSet<int> GetSourceNames(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return new HashSet<int>(cachedDetails.Names);
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match(
            cdId =>
            {
                // As it's a card, we  need to get the card's names from the card data.
                var card = queryCardService.GetCardById(cdId);
                return new HashSet<int>(queryCardService.GetCardNames(card));
            },
            chId =>
            {
                // As it's a character, we need to get the character's names from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                return new HashSet<int>(queryCharacterService.GetNames(character));
            },
            _ => new HashSet<int>());
    }

    public HashSet<Trait> GetSourceTraits(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return new HashSet<Trait>(cachedDetails.Traits);
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        // TODO: Get the traits from the query services instead of the card data, to ensure that any applied effects are taken into account.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match(
            cdId =>
            {
                // As it's a card, we  need to get the card's traits from the card data.
                var card = queryCardService.GetCardById(cdId);
                return new HashSet<Trait>(card.CardData.Traits);
            },
            chId =>
            {
                // As it's a character, we need to get the character's traits from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                var topCard = queryCardService.GetCardById(character.TopCard);
                return new HashSet<Trait>(topCard.CardData.Traits);
            },
            _ => new HashSet<Trait>());
    }

    public HashSet<Archetype> GetSourceArchetypes(AbilityId abilityId)
    {
        // Get the cached source details if the ability is registered, and has the granted modifier. Otherwise, resolve the source details live.
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId);
        var cachedDetails = ability is not null ? GetCachedSourceDetails(ability) : null;
        if (cachedDetails is not null)
        {
            return new HashSet<Archetype>(cachedDetails.Archetypes);
        }

        // Resolve the source handler live, based on the state of the ability in the repository.
        // TODO: Get the archetypes from the query services instead of the card data, to ensure that any applied effects are taken into account.
        var sourceHandler = GetSourceHandler(abilityId, ability);
        return sourceHandler.Match(
            cdId =>
            {
                // As it's a card, we  need to get the card's archetypes from the card data.
                var card = queryCardService.GetCardById(cdId);
                return new HashSet<Archetype>(card.CardData.Archetypes);
            },
            chId =>
            {
                // As it's a character, we need to get the character's archetypes from the query character service.
                var character = queryCharacterService.GetCharacter(chId);
                var topCard = queryCardService.GetCardById(character.TopCard);
                return new HashSet<Archetype>(topCard.CardData.Archetypes);
            },
            _ => new HashSet<Archetype>());
    }

    public bool RegisterAbility(AbilityId abilityId, AbilityHandler handler)
    {
        var ability = abilityRepository.GetAbilityById(abilityId);
        if (ability is null || abilityRepository.IsRegistered(abilityId))
        {
            // The ability does not exist or is already registered, so we cannot register it again.
            return false;
        }

        // We have to get the source details before we register, because registering it may change the source details.
        var sourceRegistrationDetails = CreateSourceRegistrationDetails(ability.Source);
        abilityRepository.RegisterAbility(abilityId, handler);
        abilityRepository.SetSourceDetails(abilityId, sourceRegistrationDetails);
        return true;
    }

    /// <summary>
    /// Creates the details of the ability's source (the character or card handling it) as they are right now,
    /// to be stored at the point in time of registration.
    /// </summary>
    /// <param name="handler">The handler the ability is being registered to.</param>
    /// <returns>The source's details, or null when the handler is neither a character nor a card (for example a player).</returns>
    private AbilitySourceDetails? CreateSourceRegistrationDetails(AbilityHandler handler)
    {
        if (handler.IsCharacter)
        {
            var character = queryCharacterService.GetCharacter(handler.AsCharacter);
            var topCard = queryCardService.GetCardById(character.TopCard);

            // TODO: Make sure all the properties are being retrieved from the query character service.
            return new AbilitySourceDetails(
                queryCharacterService.GetCardTypes(character),
                queryCharacterService.GetColour(character),
                queryCharacterService.GetLevel(character),
                queryCharacterService.GetDp(character),
                queryCharacterService.GetNames(character),
                new HashSet<Trait>(topCard.CardData.Traits),
                new HashSet<Archetype>(topCard.CardData.Archetypes));
        }

        if (handler.IsCard)
        {
            var card = queryCardService.GetCardById(handler.AsCard);

            // TODO: Make sure all the properties are being retrieved from the query card service.
            return new AbilitySourceDetails(
                card.CardData.CardType,
                card.CardData.Colour,
                card.CardData.Level > 0 ? card.CardData.Level : null,
                card.CardData.DP >= 0 ? card.CardData.DP : null,
                queryCardService.GetCardNames(card),
                new HashSet<Trait>(card.CardData.Traits),
                new HashSet<Archetype>(card.CardData.Archetypes));
        }

        return null;
    }

    private static AbilitySourceDetails? GetCachedSourceDetails(RegisteredAbility ability)
    {
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted))
        {
            // As the ability is not granted, the source details are not meant to be cached.
            // So we return null to indicate that the source details should be resolved live.
            return null;
        }

        return ability.SourceDetails;
    }

    private AbilityHandler GetSourceHandler(AbilityId abilityId, RegisteredAbility? ability)
    {
        if (ability is null)
        {
            // If the ability is not registered, we can still get its source from the original ability.
            // If the ability is not in the repository, we throw an exception as it was an invalid call.
            return abilityRepository.GetAbilityById(abilityId)?.Source
                   ?? throw new InvalidGameOperationException($"The ability with ID {abilityId} does not exist in the repository.");
        }
        
        // If the ability is not a granted ability, we should instead check it against the handler.
        return ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted)
            ? ability.Source
            : ability.Handler;
    }
}