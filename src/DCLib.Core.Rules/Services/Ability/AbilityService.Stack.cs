namespace DCLib.Core.Rules.Services.Ability;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;

internal sealed partial class AbilityService
{
    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        var ability = abilityRepository.GetRegisteredAbilityById(abilityId)
            ?? throw new ArgumentOutOfRangeException($"Could not find ability '{abilityId}'.");
        if (ability.AbilityType is not AbilityType.Triggered)
        {
            return false;
        }

        // Attempt to remove the ability from the stack if it exists on the most recent stack.
        if (!abilityStackRepository.RemoveTriggeredAbility(abilityId))
        {
            return false;
        }

        // Regardless of whether the activation was successful, the ability was successfully popped
        // from the stack.
        ActivateAbility(ability);
        return true;
    }

    public IReadOnlyList<AbilityId> AddTriggeredAbilitiesToCluster(EventProperties properties)
    {
        var abilities = abilityRepository.GetTriggeredAbilitiesByEvent(properties.TriggerEvent);
        var abilitiesTriggered = new List<AbilityId>();
        var triggerCluster = new TriggerCluster();
        foreach (var ability in abilities)
        {
            // Check ability's handler is in the correct location.
            if (ability.Location is not Location.Unknown and not Location.AllZones && !ability.Handler.Match(
                    onCard: c => (gameFieldRepository.GetCardLocation(c) & ability.Location) > 0,
                    onCharacter: i => (gameFieldRepository.GetCharacterLocation(i) & ability.Location) > 0,
                    onPlayer: p => false))
            {
                continue;
            }

            // Check if the ability fulfils its conditions.
            var handlerPlayer = GetHandlerPlayer(ability);
            var success = ability.Condition is null || ability.Condition(
                ability: ability.AbilityIdentifier,
                user: handlerPlayer,
                targetCards: properties.TargetCards,
                targetCharacters: properties.TargetCharacters,
                targetPlayer: properties.TargetPlayer,
                triggerEvent: properties.TriggerEvent,
                reasonAbility: properties.ReasonAbility,
                reasonPlayer: GetReasonPlayer(properties));
            if (!success)
            {
                continue;
            }

            abilitiesTriggered.Add(ability.AbilityIdentifier);
            var turnPlayer = gameStateRepository.GetTurnPlayer();
            if (turnPlayer == handlerPlayer)
            {
                triggerCluster.TurnPlayerAbilities.Add(new(ability, properties));
            }
            else
            {
                triggerCluster.OpponentAbilities.Add(new(ability, properties));
            }
        }

        abilityStackRepository.AddToNextTriggerCluster(triggerCluster);
        return abilitiesTriggered;
    }

    public bool AddTriggerClusterToAbilityStack()
    {
        return abilityStackRepository.AddTriggerClusterToAbilityStack();
    }

    public (Player Player, IEnumerable<AbilityId> Abilities) GetTriggeredAbilitiesToActivate()
    {
        var (isTurnPlayer, abilities) = abilityStackRepository.GetTriggeredAbilitiesToActivate();
        var turnPlayer = gameStateRepository.GetTurnPlayer();
        return (
            Player: isTurnPlayer ? turnPlayer : Player.InvertPlayer(turnPlayer),
            Abilities: abilities);
    }
}
