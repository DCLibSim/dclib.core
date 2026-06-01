namespace DCLib.Core.Rules.Services;

using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// Provides internal character queries and character actions.
/// </summary>
internal interface ICharacterService
{
    public Player GetController(GameCharacter character);
    public bool DigivolveCharacter(GameCharacter character, GameCard card, Player reasonPlayer);
    public GameCharacter PlayCharacter(Player reasonPlayer, GameCard card, Location location);
    public bool? IsDigimon(GameCharacter character);
    public bool? IsTamer(GameCharacter character);
    public bool? IsCanSuspend(GameCharacter character);
    public bool? IsSuspended(GameCharacter character);
}
