namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Models;
using Types;

/// <summary>
/// A public API for manipulating an Ability's game state information.
/// </summary>
public partial interface IAbilityService
{
    /// <summary>
    /// Gets the keyword that an ability <em>is</em> (for example Blocker).
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's keyword, or <see cref="AbilityKeyword.None"/> if it is not a keyword.</returns>
    public AbilityKeyword GetKeyword(AbilityId abilityId);

    /// <summary>
    /// Sets the keyword that an ability <em>is</em>. An ability is at most one keyword.
    /// </summary>
    /// <param name="abilityId">The ability to change.</param>
    /// <param name="keyword">The keyword. A value the engine does not name is a custom keyword, and is stored as it is.</param>
    public void SetKeyword(AbilityId abilityId, AbilityKeyword keyword);

    /// <summary>
    /// Gets the keyword actions that an ability <em>performs</em> (for example Recover and Draw).
    /// </summary>
    /// <param name="abilityId">The ability to read.</param>
    /// <returns>The ability's keyword action flags.</returns>
    public EffectKeyword GetKeywordAction(AbilityId abilityId);

    /// <summary>
    /// Sets the keyword actions that an ability <em>performs</em>.
    /// </summary>
    /// <param name="abilityId">The ability to change.</param>
    /// <param name="keywordAction">The keyword action flags. Bits the engine does not name are custom keyword actions, and are stored as they are.</param>
    public void SetKeywordAction(AbilityId abilityId, EffectKeyword keywordAction);

    /// <summary>
    /// Checks whether an ability <em>is</em> the given keyword.
    /// </summary>
    /// <param name="abilityId">The ability to check.</param>
    /// <param name="keyword">The keyword. <see cref="AbilityKeyword.None"/> never matches.</param>
    /// <returns><see langword="true"/> if the ability is exactly that keyword; otherwise <see langword="false"/>.</returns>
    public bool IsKeyword(AbilityId abilityId, AbilityKeyword keyword);

    /// <summary>
    /// Checks whether an ability <em>performs</em> every one of the given keyword actions.
    /// </summary>
    /// <param name="abilityId">The ability to check.</param>
    /// <param name="keywordAction">The keyword action flags. <see cref="EffectKeyword.None"/> never matches.</param>
    /// <returns><see langword="true"/> if every given flag is set on the ability; otherwise <see langword="false"/>.</returns>
    public bool HasKeywordAction(AbilityId abilityId, EffectKeyword keywordAction);

    /// <summary>
    /// Gets the abilities of a handler (a character or a card) that <em>are</em> the given keyword, including abilities from its other cards.
    /// </summary>
    /// <param name="handler">The handler to look at: a character (which includes abilities from its other cards) or a card.</param>
    /// <param name="keyword">The keyword. <see cref="AbilityKeyword.None"/> matches nothing.</param>
    /// <returns>The matching abilities.</returns>
    public IReadOnlyList<AbilityId> GetAbilitiesForHandlerWithKeyword(AbilityHandler handler, AbilityKeyword keyword);

    /// <summary>
    /// Gets the abilities of a handler (a character or a card) that <em>perform</em> every one of the given keyword actions.
    /// </summary>
    /// <param name="handler">The handler to look at: a character (which includes abilities from its other cards) or a card.</param>
    /// <param name="keywordAction">The keyword action flags. <see cref="EffectKeyword.None"/> matches nothing.</param>
    /// <returns>The matching abilities.</returns>
    public IReadOnlyList<AbilityId> GetAbilitiesForHandlerWithKeywordAction(AbilityHandler handler, EffectKeyword keywordAction);
}
