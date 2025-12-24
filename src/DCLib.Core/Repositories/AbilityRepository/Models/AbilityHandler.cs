namespace DCLib.Core.Repositories.AbilityRepository.Models;

using DCLib.Core.Game;
using Game.Models;

/// <summary>
/// A discriminated union between either a <see cref="GameCard"/> or a <see cref="GameInstance"/>.
/// It is used for determining the handler of an ability.
/// </summary>
internal readonly struct AbilityHandler
{
    private readonly GameCard? card;

    private readonly GameInstance? instance;
    
    public AbilityHandler(GameCard card)
    {
        this.card = card;
    }

    public AbilityHandler(GameInstance instance)
    {
        this.instance = instance;
    }
    
    public bool IsCard => card != null;
    
    public bool IsInstance => instance != null;
    
    public object Value => (card as object) ?? (instance as object) ?? throw new InvalidOperationException("AbilityHandler has no value.");

    public T Match<T>(Func<GameCard, T> onCard, Func<GameInstance, T> onInstance)
    {
        if (IsCard)
        {
            return onCard(card!);
        }

        if (IsInstance)
        {
            return onInstance(instance!);
        }
        
        throw new InvalidOperationException("AbilityHandler has no value.");
    }
    
    // Implicit conversions
    public static implicit operator AbilityHandler(GameCard card) => new(card);
    public static implicit operator AbilityHandler(GameInstance instance) => new(instance);
}