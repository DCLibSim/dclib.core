namespace DCLib.Effects.LuaHost.Functions.Character;

using DCLib.Effects.LuaHost.Builder;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Character.Actions;
using DCLib.Effects.LuaHost.Functions.Character.Conditions;
using DCLib.Effects.LuaHost.Functions.Character.Properties;
using Handler;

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
            .CreateAsyncFunction<MergeFunction, MergeFunction.Request>("Merge")
            .RegisterHandlerFunctions();
        return builder;
    }
}
