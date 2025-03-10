namespace DCLib.Core.Game.Delegates;

using DCLib.Core.Data.Types;

internal static class DefaultFunctions
{
    public static bool DefaultConditionFunction(
        Ability _,
        Player _,
        IEnumerable<GameCard> _,
        Player? _,
        TriggerEvent? _,
        Ability? _,
        Player? _)
    {
        return true;
    }
}
