namespace DCLib.Effects.LuaHost.Functions.Character;

using DCLib.Effects.LuaHost.Builder;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Character.Actions;
using DCLib.Effects.LuaHost.Functions.Character.Conditions;
using DCLib.Effects.LuaHost.Functions.Character.Properties;
using Handler;
using DCLib.Effects.LuaHost.Converters.TypeConverters.LuaUserData;

internal static class LuaCharacter
{
    public static LuaStateBuilder<TState> RegisterCharacterTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Character")
            .CreateFunction<GetController, GetController.Request>("GetController")
            .CreateFunction<IsColourFunction, IsColourFunction.Request>("IsColour")
            .CreateFunction<IsLevelFunction, IsLevelFunction.Request>("IsLevel")
            .CreateFunction<IsLevelOrLowerFunction, IsLevelOrLowerFunction.Request>("IsLevelOrLower")
            .CreateFunction<IsNameFunction, IsNameFunction.Request>("IsName")
            .CreateFunction<GetTopCardFunction, GetTopCardFunction.Request>("GetTopCard")
            .CreateFunction<AddToDigivolutionCardFunction, AddToDigivolutionCardFunction.Request>("AddToDigivolutionCard")
            .CreateFunction<GetDigivolutionCardsFunction, GetDigivolutionCardsFunction.Request>("GetDigivolutionCards")
            .CreateFunction<GetDpFunction, GetDpFunction.Request>("GetDP")
            .CreateFunction<IsSuspendedFunction, IsSuspendedFunction.Request>("IsSuspended")
            .CreateFunction<CanDeclareAttackFunction, CanDeclareAttackFunction.Request>("CanDeclareAttack")
            .CreateFunction<CanAttackPlayerFunction, CanAttackPlayerFunction.Request>("CanAttackPlayer")
            .CreateFunction<CanAttackTargetFunction, CanAttackTargetFunction.Request>("CanAttackTarget")
            .CreateFunction<IsTamerFunction, IsTamerFunction.Request>("IsTamer")
            .CreateFunction<IsDigimonFunction, IsDigimonFunction.Request>("IsDigimon")
            .CreateFunction<DigivolveFunction, DigivolveFunction.Request>("Digivolve")
            .CreateFunction<LinkFunction, LinkFunction.Request>("Link")
            .CreateAsyncFunction<LinkCharacterFunction, LinkCharacterFunction.Request>("LinkCharacter")
            .CreateFunction<IsCharacterTraitFunction, IsCharacterTraitFunction.Request>("IsTrait")
            .CreateFunction<IsRemovedFunction, IsRemovedFunction.Request>("IsRemoved")
            .CreateFunction<GetLinkedCardsFunction, GetLinkedCardsFunction.Request>("GetLinks")
            .CreateFunction<GetMaximumLinksFunction, GetMaximumLinksFunction.Request>("GetMaximumLinks")
            .CreateFunction("Is", args => IsKind(args, LuaIdKind.Character))
            .CreateAsyncFunction<MergeFunction, MergeFunction.Request>("Merge")
            .RegisterHandlerFunctions();
        return builder;
    }

    internal static LuaValue IsKind(LuaFuncArguments args, LuaIdKind kind) =>
        args.Length > 0 && args[0].Type is LuaValueType.UserData && args[0].Read<LuaId>().Kind == kind;
}
