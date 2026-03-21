namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Abstractions.Models;
using Types;

/// <summary>
/// A service used for performing publicly available actions to an ability.
/// </summary>
public interface IAbilityService
{
    public bool ActivateAbility(AbilityId abilityId);
    public StringIdentifier? GetAbilityDescription(AbilityId abilityId);
    public AbilityId? GetCurrentActivatingAbility();
    public GameCardId? GetHandlerCard(AbilityId abilityId);
    public Player GetHandlerPlayer(AbilityId abilityId);
    public GameCardId? GetOriginalSourceCard(AbilityId abilityId);
    public GameCardId? GetSourceCard(AbilityId abilityId);
}