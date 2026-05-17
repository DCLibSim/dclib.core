namespace DCLib.Core.Rules.Abstractions.Delegates;

using System.Diagnostics.CodeAnalysis;
using Models;
using Types;

internal static class DefaultFunctions
{
    public static readonly ConditionFunc DefaultConditionFunction = (_, _, _, _, _, _, _, _) => true;

    public static readonly ContinuousTargetFunc DefaultTargetFunction = (_, _, _, _, _) => true;
}
