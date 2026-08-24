namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;
using Models;

/// <summary>
/// Provides internal digivolution rule queries.
/// </summary>
internal interface IDigivolutionService
{
    public bool CardIsDigivolveable(
        GameCard card,
        Reason reasonModifier = Reason.None,
        GameCharacter? character = null,
        RegisteredAbility? reasonAbility = null);

    public bool CharacterIsDigivolveable(
        GameCharacter character,
        Reason reasonModifier = Reason.None,
        GameCard? card = null,
        RegisteredAbility? reasonAbility = null);

    public IList<RegisteredAbility> GetDigivolutionConditions(
        GameCard card,
        Reason reasonModifier = Reason.None,
        GameCharacter? character = null,
        RegisteredAbility? reasonAbility = null);

    public bool ConditionCanDigivolveFromCharacter(
        RegisteredAbility digivolveCondition,
        GameCard card,
        GameCharacter character,
        RegisteredAbility? reasonAbility = null);
}
