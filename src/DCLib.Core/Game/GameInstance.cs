namespace DCLib.Core.Game;

using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;

/// <summary>
/// Refers to the entity that appears in the <see cref="Location.BattleArea"/> or <see cref="Location.BreedingArea"/>.
/// </summary>
internal sealed class GameInstance
{
    /// <summary>
    /// The unique identifier of the instance on the field.
    /// </summary>
    public required GameInstanceId FieldIdentifier { get; set; }

    /// <summary>
    /// The player that owns the game instance.
    /// </summary>
    public required Player Controller { get; set; }

    /// <summary>
    /// The location of the entity, it can only ever be part of either the <see cref="Location.BattleArea"/> or <see cref="Location.BreedingArea"/>.
    /// </summary>
    public Location Location { get; set; }

    /// <summary>
    /// The cards that belong as digivolution cards for the Digimon or Tamer instance.
    /// It determines the inherited abilities that the Digimon has gained.
    /// </summary>
    public List<GameCard> Stack { get; private set; } = [];

    /// <summary>
    /// The top card of the instance, it determines all of its properties.
    /// </summary>
    public required GameCard TopCard { get; set; }

    /// <summary>
    /// If the game instance on the field is suspended.
    /// </summary>
    public bool Suspended { get; set; }

    /// <summary>
    /// Changes the top card to a new card.
    /// </summary>
    /// <param name="gameCard">The new card to be added to the stack.</param>
    public void AddTopCard(GameCard gameCard)
    {
        this.Stack.Add(TopCard);
        UpdateTopCard(gameCard);
    }

    /// <summary>
    /// Digivolves the instance into a new card.
    /// </summary>
    /// <param name="gameCard">The card to place as the new top-card.</param>
    public void Digivolve(GameCard gameCard)
    {
        this.Stack.Insert(0, TopCard);
        TopCard = gameCard;
    }

    /// <summary>
    /// Removes the top card from the instance, and provides it back.
    /// If the card has no other cards in the stack, it will not remove the top card
    /// and will not provide anything back.
    /// </summary>
    /// <returns>The card that got removed from the stack.</returns>
    public GameCard? RemoveTopCard()
    {
        // The top card cannot be removed if it's the only card in the instance.
        if (Stack.Count == 0)
        {
            return null;
        }

        var previousTopCard = TopCard;
        UpdateTopCard(this.Stack[0]);
        this.Stack.RemoveAt(0);
        return previousTopCard;
    }

    /// <summary>
    /// Checks if any card in this instance is the game card id. (Top Card, Linked Card(s), or Digivolution card(s).)
    /// </summary>
    /// <param name="gameCardId">The unique identifier of the card.</param>
    /// <returns>If the identifier is part of this instance.</returns>
    public bool IsStackContains(GameCardId gameCardId)
    {
        if (this.TopCard.FieldId == gameCardId)
        {
            return true;
        }

        if (this.Stack.Any(c => c.FieldId == gameCardId))
        {
            return true;
        }

        return false;
    }

    private void UpdateTopCard(GameCard gameCard)
    {
        TopCard = gameCard;
    }
}