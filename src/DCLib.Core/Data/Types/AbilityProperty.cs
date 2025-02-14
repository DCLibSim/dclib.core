namespace DCLib.Core.Data.Types;

/// <summary>
/// Determines special properties of an ability that may affect gameplay.
/// Also used for categorisation.
/// </summary>
[Flags]
public enum AbilityProperty
{
    // An ability that has no special properties. Should not be applied to an ability.
    None = 0,
    // An effect applied by an ability, (e.g. -DP for turn)
    Effect = 1 << 0,
    // An ability given to a card (e.g. '[On Deletion] Gain 1 memory')
    Ability = 1 << 1,
    // A property that is part of the card (e.g. Digivolve)
    Rule = 1 << 2,
    // A special rule that is part of the card (e.g. Special Digivolve/DNA Digivolve/DigiXros)
    SpecialRule = 1 << 3
}