namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;

internal interface IAttackService
{
    public IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackOptions(Player turnPlayer);
    public bool IsAbleToAttack(GameCharacter character, bool checkAttackCost = true);
    public bool IsAbleToAttackPlayer(GameCharacter attacker, bool checkAttackCost = false);
    public bool IsAbleToAttackTarget(GameCharacter attacker, GameCharacter target, bool checkAttackCost = true);
}

/// <summary>
/// Provides the functionality to check what attacks are legal.
/// </summary>
internal sealed class AttackService : IAttackService
{
    private readonly ICharacterService characterService;
    private readonly IGameStateService gameStateService;

    public AttackService(
        ICharacterService characterService,
        IGameStateService gameStateService)
    {
        this.characterService = characterService;
        this.gameStateService = gameStateService;
    }

    public IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackOptions(Player turnPlayer)
    {
        var validAttackers = gameStateService.GetMatchingCharacters(
            filter: (character, _) => IsAbleToAttack(character),
            referencePlayer: turnPlayer,
            locationSelf: Location.BattleArea,
            locationOpponent: Location.Unknown);

        return validAttackers.SelectMany(GetAttackTargets);

        IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackTargets(GameCharacter attacker)
        {
            var characterTargets = gameStateService.GetMatchingCharacters(
                    filter: (target, _) => IsAbleToAttackTarget(attacker, target),
                    referencePlayer: turnPlayer,
                    locationSelf: Location.Unknown,
                    locationOpponent: Location.BattleArea)
                .Select(target => (attacker.CharacterIdentifier, (GameCharacterId?)target.CharacterIdentifier));

            return IsAbleToAttackPlayer(attacker)
                ? [(attacker.CharacterIdentifier, null), ..characterTargets]
                : characterTargets;
        }
    }

    public bool IsAbleToAttack(GameCharacter character, bool checkAttackCost = true)
    {
        var turnPlayer = gameStateService.GetTurnPlayer();
        return characterService.GetController(character) == turnPlayer
            && characterService.IsDigimon(character) == true
            && (!checkAttackCost || IsAbleToPayAttackCost(character));
    }

    public bool IsAbleToAttackPlayer(GameCharacter attacker, bool checkAttackCost = false)
    {
        return IsAbleToAttack(attacker, checkAttackCost);
    }

    public bool IsAbleToAttackTarget(GameCharacter attacker, GameCharacter target, bool checkAttackCost = true)
    {
        return IsAbleToAttack(attacker, checkAttackCost)
            && characterService.IsDigimon(target) == true
            && characterService.IsSuspended(target) == true;
    }

    private bool IsAbleToPayAttackCost(GameCharacter character)
    {
        return characterService.IsCanSuspend(character) == true;
    }
}
