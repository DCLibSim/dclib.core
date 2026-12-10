namespace DCLib.Core.Rules.Abstractions.Models;

using System;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// The object an ability keeps track of in its <see cref="Ability.LabelObject"/>: any identifier in the rules engine, or none.
/// </summary>
/// <remarks>
/// The identifier is stored as itself, so its type says which kind of object it is. Read it with <see cref="TryGet{T}"/>,
/// or pattern match on <see cref="Value"/>. A label object can only be made from one of the identifier types below (through
/// their implicit conversions), so <see cref="Value"/> is always one of them, or <see langword="null"/> for <see cref="None"/>:
/// <list type="bullet">
/// <item><see cref="AbilityId"/></item>
/// <item><see cref="GameCardId"/></item>
/// <item><see cref="GameCharacterId"/></item>
/// <item><see cref="CardFieldId"/></item>
/// </list>
/// A player is not a label object: keep track of one in <see cref="Ability.Label"/> instead.
/// </remarks>
public readonly record struct LabelObject
{
    private LabelObject(object value) => Value = value;

    /// <summary>No label object. This is also the <see langword="default"/> value.</summary>
    public static LabelObject None => default;

    /// <summary>
    /// The identifier, boxed, or <see langword="null"/> when there is none.
    /// It is always an <see cref="AbilityId"/>, <see cref="GameCardId"/>, <see cref="GameCharacterId"/> or <see cref="CardFieldId"/>.
    /// </summary>
    public object? Value { get; }

    /// <summary>Whether there is no label object.</summary>
    public bool IsNone => Value is null;

    /// <summary>Gets the identifier if it is of type <typeparamref name="T"/>.</summary>
    /// <typeparam name="T">The identifier type to read.</typeparam>
    /// <param name="identifier">The identifier, if it is of type <typeparamref name="T"/>.</param>
    /// <returns>Whether the label object is an identifier of type <typeparamref name="T"/>.</returns>
    public bool TryGet<T>([MaybeNullWhen(false)] out T identifier)
        where T : struct
    {
        if (Value is T value)
        {
            identifier = value;
            return true;
        }

        identifier = default;
        return false;
    }

    /// <inheritdoc/>
    public override string ToString() => Value?.ToString() ?? "None";

    /// <summary>Makes a label object of an ability.</summary>
    /// <param name="abilityId">The ability.</param>
    public static implicit operator LabelObject(AbilityId abilityId) => new(abilityId);

    /// <summary>Makes a label object of a card.</summary>
    /// <param name="gameCardId">The card.</param>
    public static implicit operator LabelObject(GameCardId gameCardId) => new(gameCardId);

    /// <summary>Makes a label object of a character.</summary>
    /// <param name="gameCharacterId">The character.</param>
    public static implicit operator LabelObject(GameCharacterId gameCharacterId) => new(gameCharacterId);

    /// <summary>Makes a label object of a card field.</summary>
    /// <param name="cardFieldId">The card field.</param>
    public static implicit operator LabelObject(CardFieldId cardFieldId) => new(cardFieldId);
}
