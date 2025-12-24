namespace DCLib.Core.Game.Delegates;

using System.Diagnostics.CodeAnalysis;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Models;

internal static class DefaultFunctions
{
    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Parameters are discarded and are required to match the type.")]
    public static bool DefaultConditionFunction(
        Ability _a,
        Player _u,
        IEnumerable<GameCard> _c,
        Player? _tp,
        TriggerEvent? _ev,
        Ability? _ra,
        Player? _rp)
    {
        return true;
    }
}
