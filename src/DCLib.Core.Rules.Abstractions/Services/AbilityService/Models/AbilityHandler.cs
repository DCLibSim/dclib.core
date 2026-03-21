namespace DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;

using Abstractions.Models;
using Types;

/// <summary>
/// A discriminated union between either a <see cref="GameCard"/> or a <see cref="GameInstance"/>.
/// It is used for determining the handler of an ability.
/// </summary>
public readonly struct AbilityHandler
{
    private readonly GameCardId? card;

    private readonly GameInstanceId? instance;

    private readonly Player? player;

    private AbilityHandler(GameCardId card)
    {
        this.card = card;
    }

    private AbilityHandler(GameInstanceId instance)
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

    public T Match<T>(Func<GameCardId, T> onCard, Func<GameInstanceId, T> onInstance, Func<Player, T> onPlayer)
    {
        if (IsCard)
        {
            return onCard(card!.Value);
        }

        if (IsInstance)
        {
            return onInstance(instance!.Value);
        }

        if (IsPlayer)
        {
            return onPlayer(player!.Value);
        }
        
        throw new InvalidOperationException("AbilityHandler has no value.");
    }
    
    // Implicit conversions
    public static implicit operator AbilityHandler(GameCardId card) => new(card);
    
    public static implicit operator AbilityHandler(GameInstanceId instance) => new(instance);

    public static implicit operator AbilityHandler(Player player) => new(player);
}