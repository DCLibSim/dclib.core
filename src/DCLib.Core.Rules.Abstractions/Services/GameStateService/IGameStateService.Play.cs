namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Plays cards for a player as an effect does, from wherever they are (for example a card revealed from security).
    /// </summary>
    /// <remarks>
    /// The cards go through the same play as a play from the hand: the memory cost is paid (and can be reduced or replaced), interrupts such as
    /// DigiXros can open, and the Played event is raised so that [On Play] abilities trigger. Only a card with a play cost can be played.
    /// </remarks>
    /// <param name="cards">The cards to play.</param>
    /// <param name="player">The player who plays the cards, and who pays for them.</param>
    /// <param name="location">Where the cards enter the field. <c>null</c> is the battle area.</param>
    /// <param name="overrideCost">The memory cost to pay instead of the cards' own play cost. Pass 0 to play without paying the cost. <c>null</c> pays the play cost.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task representing how many of the cards were played.</returns>
    public Task<int> PlayCards(
        IReadOnlyList<GameCardId> cards,
        Player player,
        Location? location = null,
        int? overrideCost = null,
        CancellationToken cancellationToken = default);
}
