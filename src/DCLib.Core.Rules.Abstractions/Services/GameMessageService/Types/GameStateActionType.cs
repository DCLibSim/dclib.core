namespace DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;

using Models;

/// <summary>
/// The types of game actions a player can act upon.
/// </summary>
public enum GameStateActionType
{
    /// <summary>
    /// An action where the turn player chooses to set their own memory to -3.
    /// Not associated with any identifier, as there is no target to select for passing turn.
    /// </summary>
    PassTurn = 0,
    /// <summary>
    /// An action where the player can play a Digimon or Tamer card.
    /// Associated with a <see cref="GameCardId"/>.
    /// </summary>
    Play = 1,
    /// <summary>
    /// An action where the player can Digivolve into a Digimon card.
    /// Associated with a <see cref="GameCardId"/>.
    /// </summary>
    Digivolve = 2,
    /// <summary>
    /// An action where the player can activate an Ability.
    /// Associated with a <see cref="AbilityId"/>.
    /// </summary>
    Activate = 3,
    /// <summary>
    /// An action where the player can attack with a Digimon stack.
    /// Associated with a <see cref="GameCharacterId"/>.
    /// </summary>
    Attack = 4,
    /// <summary>
    /// An action where the player uses an Option card.
    /// Associated with a <see cref="GameCardId"/>.
    /// </summary>
    /// <remarks>
    /// Thinking of removing this, as it might be possible for Options to also be activateable in [Counter] timing. In which case,
    /// we need to make it an ability modifier instead.
    /// </remarks>
    Use = 5,
}
