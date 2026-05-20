namespace DCLib.Core.Rules.Abstractions.Delegates;

internal static class DefaultFunctions
{
    public static readonly ConditionFunc DefaultConditionFunction = (_, _, _, _, _, _, _, _) => true;

    public static readonly TargetFunc DefaultTargetFunction = (_, _, _, _, _) => true;
}
