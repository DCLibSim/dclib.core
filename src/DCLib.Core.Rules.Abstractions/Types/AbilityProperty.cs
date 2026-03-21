namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Determines special properties of an ability that may affect gameplay.
/// Also used for categorisation.
/// </summary>
[Flags]
public enum AbilityProperty
{
    /// <summary>
    /// An ability that has no special properties. Should not be applied to an ability.
    /// </summary>
    None = 0,
    /// <summary>
    /// An effect applied by an ability, (e.g. -DP for turn)
    /// </summary>
    Effect = 1 << 0,
    /// <summary>
    /// An ability given to a card (e.g. '[On Deletion] Gain 1 memory')
    /// </summary>
    Ability = 1 << 1,
    /// <summary>
    /// A property that is part of the card (e.g. Digivolve)
    /// </summary>
    Rule = 1 << 2,
    /// <summary>
    /// A special rule that is part of the card (e.g. Special Digivolve/DNA Digivolve/DigiXros)
    /// </summary>
    SpecialRule = 1 << 3
}