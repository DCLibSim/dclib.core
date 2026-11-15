namespace DCLib.Effects.LuaHost.Functions.Group;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Effects.LuaHost.Builder;
using Microsoft.Extensions.DependencyInjection;
using NuLua;

/// <summary>Registers the <c>CardGroup</c>, <c>CharacterGroup</c> and <c>AbilityGroup</c> tables.</summary>
internal static class LuaGroups
{
    public static LuaStateBuilder<TState> RegisterGroupTables<TState>(
        this LuaStateBuilder<TState> builder,
        IServiceProvider serviceProvider)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(serviceProvider);

        RegisterGroupTable<TState, GameCardId>(builder, serviceProvider, "CardGroup");
        RegisterGroupTable<TState, GameCharacterId>(builder, serviceProvider, "CharacterGroup");
        RegisterGroupTable<TState, AbilityId>(builder, serviceProvider, "AbilityGroup");

        // Runs once the three method tables above have been added to the state.
        builder.AddInitializer(_ =>
        {
            serviceProvider.GetRequiredService<LuaGroup<GameCardId>>().Initialize();
            serviceProvider.GetRequiredService<LuaGroup<GameCharacterId>>().Initialize();
            serviceProvider.GetRequiredService<LuaGroup<AbilityId>>().Initialize();
        });
        return builder;
    }

    private static void RegisterGroupTable<TState, TId>(
        LuaStateBuilder<TState> builder,
        IServiceProvider serviceProvider,
        string kind)
        where TState : ILuaState<TState>
        where TId : struct, IEquatable<TId>
    {
        // Resolved per call, because a group needs the built Lua state, which does not exist while the builder is configured.
        LuaGroup<TId> Group() => serviceProvider.GetRequiredService<LuaGroup<TId>>();

        builder.CreateTable(kind)
            .CreateFunction("CreateGroup", args => Group().CreateGroup(args))
            .CreateFunction("New", args => Group().New(args))
            .CreateFunction("Is", args => Group().Is(args))
            .CreateFunction("GetCount", args => Group().GetCount(args))
            .CreateFunction("IsContains", args => Group().IsContains(args))
            .CreateFunction("AddCard", args => Group().AddCard(args))
            .CreateFunction("RemoveCard", args => Group().RemoveCard(args))
            .CreateFunction("Merge", args => Group().Merge(args))
            .CreateFunction("Sub", args => Group().Sub(args))
            .CreateFunction("Clone", args => Group().Clone(args))
            .CreateFunction("Clear", args => Group().Clear(args))
            .CreateFunction("ToTable", args => Group().ToTable(args))
            .CreateFunction("Filter", args => Group().Filter(args))
            .CreateFunction("FilterCount", args => Group().FilterCount(args))
            .CreateFunction("IsExists", args => Group().IsExists(args));
    }
}
