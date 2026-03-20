namespace DCLib.Core.Services.PlayerActionService;

using System;
using System.Threading.Tasks;
using DCLib.Core.Game.Models;
using DCLib.Core.Game.Types;
using DCLib.Core.Interfaces.GameMessageService.Types;
using DCLib.Core.Repositories.GameFieldRepository;
using DCLib.Core.Services.AbilityService;
using DCLib.Core.Services.CardService;
using DCLib.Core.Services.GameStateService;

/// <summary>
/// Defines the actions a player can do explicitly.
/// </summary>
internal sealed class PlayerActionService
{
    private readonly IAbilityService abilityService;
    private readonly IAbilityStackService abilityStackService;
    private readonly ICardService cardService;
    private readonly GameStateService gameplayService;

    public PlayerActionService(
        IAbilityService abilityService,
        IAbilityStackService abilityStackService,
        ICardService cardService,
        GameStateService gameplayService)
    {
        this.abilityService = abilityService;
        this.abilityStackService = abilityStackService;
        this.cardService = cardService;
        this.gameplayService = gameplayService;
    }

    public bool ActivateAbility(AbilityId abilityId)
    {
        // Check if it's an immediate ability that can be activated in the immediate trigger cluster.

        // Activate the ability.
        var result = abilityService.ActivateAbility(abilityId);
        abilityStackService.AddTriggerClusterToAbilityStack();

        return result;
    }

    public bool ActivateTriggeredAbility(AbilityId abilityId)
    {
        var result = abilityStackService.ActivateTriggeredAbility(abilityId);
        abilityStackService.AddTriggerClusterToAbilityStack();

        return result;
    }

    public IEnumerable<AbilityId> GetAbilitiesToActivate()
    {
        return abilityStackService.GetTriggeredAbilitiesToActivate().Abilities;
    }

    internal async Task<IEnumerable<IGameStateAction>> GetOpenGameActions(Player player)
    {
        var cardsToPlay = gameplayService.GetMatchingCards((c, o) => cardService.CardIsPlayable(c), player, Location.Hand, Location.Unknown, null);
        var playableCards = cardsToPlay.Select(c => new PlayCardAction(c));
        return playableCards;
    }

    public bool PlayCard(Player actionPlayer, GameCardId gameCardId)
    {
        var result = gameplayService.PlayCards([gameCardId], actionPlayer, actionPlayer);

        abilityStackService.AddTriggerClusterToAbilityStack();

        return result > 0;
    }
}
