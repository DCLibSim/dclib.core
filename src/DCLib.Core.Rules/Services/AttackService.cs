namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;
using Repositories.GameCharacterRepository;
using Repositories.GameFieldRepository;
using Repositories.GameStateRepository;

internal interface IAttackService
{
    public bool DeclareAttackOnCharacter(GameCharacterId attackerId, GameCharacterId attackTargetId);
    public bool DeclareAttackOnPlayer(GameCharacterId attackerId, Player targetPlayer);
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
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateRepository gameStateRepository;

    public AttackService(
        ICharacterService characterService,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateRepository gameStateRepository)
    {
        this.characterService = characterService;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateRepository = gameStateRepository;
    }

    public bool DeclareAttackOnCharacter(GameCharacterId attackerId, GameCharacterId attackTargetId)
    {
        throw new NotImplementedException();
    }

    public bool DeclareAttackOnPlayer(GameCharacterId attackerId, Player targetPlayer)
    {
        throw new NotImplementedException();
    }

    public IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackOptions(Player turnPlayer)
    {
        var validAttackers = gameFieldRepository.GetCharactersInBattleArea(turnPlayer)
            .Select(gameCharacterRepository.Get)
            .OfType<GameCharacter>()
            .Where(character => IsAbleToAttack(character));

        return validAttackers.SelectMany(GetAttackTargets);

        IEnumerable<(GameCharacterId Attacker, GameCharacterId? Target)> GetAttackTargets(GameCharacter attacker)
        {
            var opponent = Player.InvertPlayer(turnPlayer);
            var characterTargets = gameFieldRepository.GetCharactersInBattleArea(opponent)
                .Select(gameCharacterRepository.Get)
                .OfType<GameCharacter>()
                .Where(target => IsAbleToAttackTarget(attacker, target))
                .Select(target => (attacker.CharacterIdentifier, (GameCharacterId?)target.CharacterIdentifier));

            return IsAbleToAttackPlayer(attacker)
                ? [(attacker.CharacterIdentifier, null), ..characterTargets]
                : characterTargets;
        }
    }

    public bool IsAbleToAttack(GameCharacter character, bool checkAttackCost = true)
    {
        var turnPlayer = gameStateRepository.GetTurnPlayer();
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
