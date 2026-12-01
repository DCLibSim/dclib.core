namespace DCLib.Core.Rules.BaseQueryServices.Abilities;

using Abstractions.Exceptions;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.EffectFlagRepository.Models;

/// <summary>
/// Read-only queries over abilities: where they are registered, who handles them,
/// and the cards they come from. Never changes game state.
/// </summary>
internal interface IQueryAbilityService
{
    /// <summary>
    /// Checks whether the activation count limit for an ability has been reached.
    /// </summary>
    /// <param name="ability">The ability that has the activation count limit.</param>
    /// <returns><see langword="true"/> if the activation count limit has been reached; otherwise <see langword="false"/>.</returns>
    public bool CheckActivationCountLimit(RegisteredAbility ability);

    /// <summary>
    /// Gets all the abilities registered to a handler.
    /// Refresh the applied effect service first if continuous abilities must be up to date.
    /// </summary>
    /// <param name="handler">The handler to check against.</param>
    /// <param name="type"></param>
    /// <returns>The abilities registered to the handler, including character abilities.</returns>
    public IEnumerable<RegisteredAbility> GetAbilitiesRegisteredToHandler(AbilityHandler handler, AbilityType? type = null);

    /// <summary>
    /// Gets the abilities of a handler (a character or a card) that <em>are</em> the given keyword (for example Blocker), including abilities that come
    /// from the character's other cards (inherited and link effects).
    /// </summary>
    /// <param name="handler">The handler to look at: a character (which includes abilities from its other cards) or a card.</param>
    /// <param name="keyword">The keyword. <see cref="AbilityKeyword.None"/> matches nothing.</param>
    /// <returns>The abilities of the character with exactly that keyword.</returns>
    /// <remarks>
    /// Abilities are not filtered by location, and continuous abilities are only as up to date as the last applied effect refresh,
    /// as for <see cref="GetAbilitiesRegisteredToHandler"/>. A custom keyword is just another value: the match never interprets it.
    /// </remarks>
    public IEnumerable<RegisteredAbility> GetAbilitiesForHandlerWithKeyword(AbilityHandler handler, AbilityKeyword keyword);

    /// <summary>
    /// Gets the abilities of a handler (a character or a card) that <em>perform</em> every one of the given keyword actions (for example Recover and Draw).
    /// </summary>
    /// <param name="handler">The handler to look at: a character (which includes abilities from its other cards) or a card.</param>
    /// <param name="keywordAction">The keyword action flags. <see cref="EffectKeyword.None"/> matches nothing.</param>
    /// <returns>The abilities of the character whose keyword actions include all the given flags.</returns>
    /// <remarks>The same rules about location and refreshing apply as for <see cref="GetAbilitiesForHandlerWithKeyword"/>.</remarks>
    public IEnumerable<RegisteredAbility> GetAbilitiesForHandlerWithKeywordAction(AbilityHandler handler, EffectKeyword keywordAction);

    /// <summary>
    /// Checks whether an ability <em>is</em> the given keyword. An ability is one keyword, so this is an exact match.
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <param name="keyword">The keyword. <see cref="AbilityKeyword.None"/> never matches.</param>
    /// <returns><see langword="true"/> if the ability is that keyword; otherwise <see langword="false"/>.</returns>
    public bool IsKeyword(Ability ability, AbilityKeyword keyword);

    /// <summary>
    /// Checks whether an ability <em>performs</em> every one of the given keyword actions.
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <param name="keywordAction">The keyword action flags. <see cref="EffectKeyword.None"/> never matches.</param>
    /// <returns><see langword="true"/> if every given flag is set on the ability; otherwise <see langword="false"/>.</returns>
    public bool HasKeywordAction(Ability ability, EffectKeyword keywordAction);

    /// <summary>
    /// Gets the abilities of a handler (a character or a card) that have the given timing (for example When Attacking), including abilities that come
    /// from the character's other cards (inherited and link effects).
    /// </summary>
    /// <param name="handler">The handler to look at: a character (which includes abilities from its other cards) or a card.</param>
    /// <param name="timing">The timing. <see cref="Timing.None"/> matches nothing.</param>
    /// <returns>The abilities of the character with exactly that timing.</returns>
    /// <remarks>
    /// Abilities are not filtered by location, and continuous abilities are only as up to date as the last applied effect refresh,
    /// as for <see cref="GetAbilitiesRegisteredToHandler"/>. A timing is a categorical marker: a custom timing is just another value,
    /// and the match never interprets it.
    /// </remarks>
    public IEnumerable<RegisteredAbility> GetAbilitiesForHandlerWithTiming(AbilityHandler handler, Timing timing);

    /// <summary>
    /// Checks whether an ability has the given timing. An ability has one timing, so this is an exact match.
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <param name="timing">The timing. <see cref="Timing.None"/> never matches.</param>
    /// <returns><see langword="true"/> if the ability has that timing; otherwise <see langword="false"/>.</returns>
    public bool HasTiming(Ability ability, Timing timing);

    /// <summary>
    /// Gets the activation count information for a registered ability.
    /// </summary>
    /// <param name="ability">The ability to get the activation count information for.</param>
    /// <returns>
    /// The handler group or global group the ability is attached to, the number of times the ability
    /// can be activated, and the event that resets the count.
    /// </returns>
    public (HandlerEffectGroup? HandlerGroup, GlobalEffectGroup? GlobalGroup, int Count, ResetEvent ResetEvent) GetAbilityActivationCountInformation(RegisteredAbility ability);

    /// <summary>
    /// Gets an ability by its identifier, whether or not it is registered.
    /// </summary>
    /// <param name="abilityId">The identifier of the ability.</param>
    /// <returns>The registered ability if it is registered; otherwise the unregistered ability.</returns>
    /// <exception cref="InvalidGameStateException">No ability exists for the identifier.</exception>
    public Ability GetAbilityById(AbilityId abilityId);

    /// <summary>
    /// Gets the event reason to use when an ability performs an action.
    /// </summary>
    /// <param name="reasonAbility">The ability performing the action, or <see langword="null"/> if there is none.</param>
    /// <returns>
    /// <see cref="Reason.Rule"/> if there is no ability or the ability has the rule modifier;
    /// otherwise <see cref="Reason.Effect"/>.
    /// </returns>
    public Reason GetEventReasonForAbility(RegisteredAbility? reasonAbility);

    /// <summary>
    /// Gets the actual handler of an ability, with the ability type modifier applied.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>The handler that actually handles the ability.</returns>
    public AbilityHandler GetHandler(RegisteredAbility ability);

    /// <summary>
    /// Gets the player currently controlling an ability.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>The player that controls the ability.</returns>
    public Player GetHandlerPlayer(RegisteredAbility ability);

    /// <summary>
    /// Gets the card an ability was originally printed on or created from.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>The original source card, or <see langword="null"/> if it cannot be found.</returns>
    public GameCard? GetOriginalSourceCard(RegisteredAbility ability);

    /// <summary>
    /// Gets the player responsible for an event, which is the controller of the reason ability if there is one.
    /// </summary>
    /// <param name="eventProperties">The event properties, which may include a reason ability.</param>
    /// <returns>
    /// The controller of the reason ability. If the event has no reason ability, or the ability no longer exists,
    /// the event's reason player, which may be <see langword="null"/>.
    /// </returns>
    public Player? GetReasonPlayer(EventProperties eventProperties);

    /// <summary>
    /// Gets a registered ability by its identifier.
    /// </summary>
    /// <param name="abilityId">The identifier of the ability.</param>
    /// <returns>The registered ability.</returns>
    /// <exception cref="InvalidGameStateException">The ability is not registered.</exception>
    public RegisteredAbility GetRegisteredAbilityById(AbilityId abilityId);

    /// <summary>
    /// Gets the card an ability is sourced from.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns>The source card, or <see langword="null"/> if the source is a character or a player.</returns>
    public GameCard? GetSourceCard(RegisteredAbility ability);

    /// <summary>
    /// Checks whether the handler of an ability is in the correct location to activate it.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <returns><see langword="true"/> if the handler is in the correct location; otherwise <see langword="false"/>.</returns>
    public bool IsHandlerInLocation(RegisteredAbility ability);
    
    /// <summary>
    /// Checks whether an ability is mandatory.
    /// </summary>
    /// <param name="ability">The ability that we want to check.</param>
    /// <param name="eventProperties">As it's generally used within a trigger-stack, check the event properties.</param>
    /// <returns>If the ability is mandatory.</returns>
    public bool IsMandatory(RegisteredAbility ability, EventProperties? eventProperties = null);

    /// <summary>
    /// Checks whether an ability's activation condition is satisfied.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <param name="properties">The properties of an event that has just occurred, if any.</param>
    /// <returns><see langword="true"/> if the ability satisfies its activation condition; otherwise <see langword="false"/>.</returns>
    public bool IsSatisfyActivationCondition(RegisteredAbility ability, EventProperties? properties);

    /// <summary>
    /// Checks whether an ability's condition is satisfied.
    /// </summary>
    /// <param name="ability">An ability that has already been registered to the repository.</param>
    /// <param name="eventProperties">The properties of an event that has just occurred, if any.</param>
    /// <returns><see langword="true"/> if the ability satisfies its condition; otherwise <see langword="false"/>.</returns>
    public bool IsSatisfyCondition(RegisteredAbility ability, EventProperties? eventProperties = null);
}