namespace DCLib.Core.Services.GameMessageService;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;

/// <summary>
/// A service used to send information back to the client(s).
/// </summary>
public interface IGameMessageService
{
    /// <summary>
    /// Requests the client choose an ability to activate from the available ability stack.
    /// </summary>
    /// <param name="player">The player who should make the choice.</param>
    /// <param name="chooseableAbilities">The list of ability identifiers.</param>
    /// <returns>The ability identifier chosen by the client.</returns>
    public AbilityId ChooseAbility(Player player, List<AbilityId> chooseableAbilities);

    /// <summary>
    /// Requests the client chooses a card from among the listed Field Ids.
    /// </summary>
    /// <param name="player">The player who should make the choice.</param>
    /// <param name="chooseableCards">The list of field identifiers.</param>
    /// <returns>The field identifier chosen by the client.</returns>
    public GameCardId ChooseCard(Player player, List<GameCardId> chooseableCards);

    /// <summary>
    /// Requests the client chooses a card from among the listed Game Instance Field Ids.
    /// </summary>
    /// <param name="player">The player who should make the choice.</param>
    /// <param name="chooseableInstances">The game instance identifiers that can be chosen from.</param>
    /// <returns>The instance identifier chosen by the client.</returns>
    public GameInstanceId ChooseInstanceId(Player player, List<GameInstanceId> chooseableInstances);

    /// <summary>
    /// Sends back a Yes/No question to the client.
    /// </summary>
    /// <param name="player">The player that needs to make the decision.</param>
    /// <returns>True, if the player chose 'yes'. False, if the player chose 'no'.</returns>
    public bool ChooseYesNo(Player player);

    /// <summary>
    /// Initialises the game data for both players, with a list of cards and their data.
    /// </summary>
    /// <param name="cards">The cards and their specified unique identifiers.</param>
    public void InitialiseGame(Dictionary<GameCardId, MessageCardData> cards);

    /// <summary>
    /// Updates the card information and data for a specific card.
    /// </summary>
    /// <param name="fieldIdentifier">The identifier of the card.</param>
    /// <param name="card">The card information to send back.</param>
    public void UpdateGameCard(Guid fieldIdentifier, MessageCardData card);
}