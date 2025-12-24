namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Data.Types;
using Game.Models;

/// <summary>
/// A discriminated union between either a <see cref="GameCard"/> or a <see cref="GameInstance"/>.
/// It is used for determining the handler of an ability.
/// </summary>
internal readonly struct AbilityHandler
{
    private readonly GameCard? card;

    private readonly GameInstance? instance;

    private readonly Player? player;

    private AbilityHandler(GameCard card)
    {
        this.card = card;
    }

    private AbilityHandler(GameInstance instance)
    {
        this.instance = instance;
    }

    private AbilityHandler(Player player)
    {
        this.player = player;
    }
    
    public bool IsCard => card != null;
    
    public bool IsInstance => instance != null;
    
    public bool IsPlayer => player != null;
    
    public object Value => (card as object) ?? (instance as object) ?? throw new InvalidOperationException("AbilityHandler has no value.");

    public T Match<T>(Func<GameCard, T> onCard, Func<GameInstance, T> onInstance, Func<Player, T> onPlayer)
    {
        if (IsCard)
        {
            return onCard(card!);
        }

        if (IsInstance)
        {
            return onInstance(instance!);
        }

        if (IsPlayer)
        {
            return onPlayer(player!.Value);
        }
        
        throw new InvalidOperationException("AbilityHandler has no value.");
    }
    
    // Implicit conversions
    public static implicit operator AbilityHandler(GameCard card) => new(card);
    public static implicit operator AbilityHandler(GameInstance instance) => new(instance);
}