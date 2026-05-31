namespace DCLib.Core.Rules.Abstractions.Services.DigivolutionService;

using Models;
using Types;

/// <summary>
/// Provides services related to Digivolution rules and queries.
/// Implementations should determine whether cards or characters can participate in
/// digivolution, enumerate applicable digivolution conditions, and evaluate a
/// specific digivolution condition against a character source.
///
/// It does not check memory costs or other costs associated with digivolution, only whether the card and character meet the conditions to digivolve.
/// </summary>
public interface IDigivolutionService
{
    /// <summary>
    /// Determines whether the specified card is eligible to be digivolved into.
    /// </summary>
    /// <param name="cardId">The identifier of the digivolution target card (the card that would digivolve onto a character).</param>
    /// <param name="reasonModifier">Optional reason modifier used to filter or override digivolution conditions (e.g., App Fuse, DNA, Burst).</param>
    /// <param name="character">Optional character to check eligibility against; when provided the check should consider that character as the potential source.</param>
    /// <param name="reasonAbilityId">Optional ability that is the reason for this check (used to propagate rule/effect context).</param>
    /// <returns>True if the card can digivolve under the given context; otherwise false.</returns>
    public bool CardIsDigivolveable(GameCardId cardId, Reason reasonModifier = Reason.None, GameCharacterId? character = null, AbilityId? reasonAbilityId = null);

    /// <summary>
    /// Determines whether the specified character can be digivolved from (i.e., it is a valid source for digivolution).
    /// </summary>
    /// <param name="characterId">The identifier of the character to check as a potential digivolution source.</param>
    /// <param name="reasonModifier">Optional reason modifier used to filter or override digivolution conditions.</param>
    /// <param name="cardId">Optional digivolution target card; when provided the check should consider digivolving that card from the character.</param>
    /// <param name="reasonAbilityId">Optional ability that is the reason for this check (used to propagate rule/effect context).</param>
    /// <returns>True if the character is a valid source for digivolution in the given context; otherwise false.</returns>
    public bool CharacterIsDigivolveable(GameCharacterId characterId, Reason reasonModifier = Reason.None, GameCardId? cardId = null, AbilityId? reasonAbilityId = null);

    /// <summary>
    /// Gets all digivolution condition ability identifiers that apply to the specified card.
    /// </summary>
    /// <param name="gameCardId">The identifier of the digivolution target card.</param>
    /// <param name="reasonModifier">Optional reason modifier to filter conditions (e.g., App Fuse, DNA, Burst).</param>
    /// <param name="characterId">Optional character to evaluate character-specific conditions; if provided, returned conditions should be valid when applied to that character.</param>
    /// <param name="reasonAbilityId">Optional ability that is the reason for this query (used to propagate rule/effect context).</param>
    /// <returns>A list of ability identifiers representing digivolution conditions that apply to the card in the given context.</returns>
    public IList<AbilityId> GetDigivolutionConditions(GameCardId gameCardId, Reason reasonModifier = Reason.None, GameCharacterId? characterId = null, AbilityId? reasonAbilityId = null);

    /// <summary>
    /// Evaluates a specific digivolution condition ability to determine whether the
    /// provided card may digivolve from the specified character.
    /// </summary>
    /// <param name="digivolveConId">The ability identifier representing the digivolution condition to evaluate.</param>
    /// <param name="cardId">The digivolution target card identifier.</param>
    /// <param name="characterId">The character identifier that would be the source of the digivolution.</param>
    /// <param name="reasonAbilityId">Optional ability that is the reason for this evaluation (used to propagate rule/effect context).</param>
    /// <returns>True if the condition permits digivolving from the given character; otherwise false.</returns>
    public bool ConditionCanDigivolveFromCharacter(AbilityId digivolveConId, GameCardId cardId, GameCharacterId characterId, AbilityId? reasonAbilityId = null);
}